"""Differential checks over existing evidence; no evidence is generated or updated."""
import gzip
import ast
import base64
import hashlib
import json
import os
import contextlib
import io
import runpy
import struct
import subprocess
import sys
import unittest
from pathlib import Path
from unittest.mock import patch
import turn_driver
from turn_driver import step
from campaign_route_rules import canonicalize_record_handles, is_container_record, is_cure_poison_item, is_synchronous_healing_item, normalize_native_bitmap_handles, normalize_actor_refresh_latch, exact_rectangle_union, require_same_paint_host

ROOT = Path(__file__).resolve().parents[1]
DENY_EVIDENCE_WRITES = False


def normalize_level_cache_spare_slots(encoded):
    """Clear only inactive container slots whose native bytes survive from freed heap records."""
    data = bytearray.fromhex(encoded) if isinstance(encoded, str) else bytearray(encoded)
    offset = 16
    if int.from_bytes(data[14:16], 'little'):
        count = int.from_bytes(data[offset:offset + 2], 'little')
        offset += max(14, 4 + count * 10)
    for _ in range(3):
        cells = 0
        while cells < 4096:
            if offset + 2 > len(data) or data[offset] == 0 or cells + data[offset] > 4096:
                raise AssertionError('Invalid cached map RLE while normalizing inactive item slots')
            cells += data[offset]
            offset += 2
    table = offset
    offset += 512

    def read_inventory():
        nonlocal offset
        start = offset
        if offset + 10 > len(data): raise AssertionError('Truncated cached inventory record')
        container = bool(data[offset + 9] & 128)
        count = (int.from_bytes(data[offset + 36:offset + 38], 'little') if container else data[offset + 10] & 15)
        size = (max(45, (count + 8) * 5) if container else (count * 10 + 12 if count > 1 else 22))
        if offset + size > len(data): raise AssertionError('Truncated cached inventory record')
        record = bytearray(data[offset:offset + size])
        offset += size
        name = int.from_bytes(record[6:8], 'little')
        if name:
            if offset >= len(data): raise AssertionError('Truncated cached item name')
            offset += 1 + data[offset]
            if offset > len(data): raise AssertionError('Truncated cached item name')
        if container:
            capacity = int.from_bytes(record[38:40], 'little')
            if count > capacity: raise AssertionError('Invalid cached container count')
            for index in range(count):
                child = int.from_bytes(record[43 + index * 5:45 + index * 5], 'little')
                if child: read_inventory()
            spare_start = 40 + count * 5
            record[spare_start:] = bytes(size - spare_start)
            data[start:start + size] = record

    for index in range(1, 256):
        if int.from_bytes(data[table + index * 2:table + index * 2 + 2], 'little') == 0: continue
        if offset + 8 > len(data): raise AssertionError('Truncated cached map object')
        obj = data[offset:offset + 8]
        offset += 8
        actor = int.from_bytes(obj[0:2], 'little')
        if actor:
            if offset + 19 > len(data): raise AssertionError('Truncated cached creature')
            actor_start = offset
            size = max(38, 34 + data[offset + 18] * 4)
            if offset + size > len(data): raise AssertionError('Truncated cached creature attacks')
            actor_record = data[offset:offset + size]
            offset += size
            if int.from_bytes(actor_record[8:10], 'little'): read_inventory()
        if int.from_bytes(obj[2:4], 'little'): read_inventory()
    if len(data) - offset > 4 or any(data[offset:]):
        raise AssertionError('Unexpected cached level tail while normalizing inactive item slots')
    return data.hex()


def evidence_write_guard(event, args):
    if DENY_EVIDENCE_WRITES and event == 'open' and isinstance(args[0], (str, bytes, os.PathLike)):
        path = Path(os.fsdecode(args[0])).resolve()
        if path.is_relative_to(ROOT / 'evidence') and args[2] & (os.O_WRONLY | os.O_RDWR):
            raise RuntimeError('Native step attempted to write evidence: ' + str(path))


def normalize_level_caches(caches):
    if not caches:
        return None
    normalized = dict(caches)
    for kind in ('memory', 'disk'):
        normalized[kind] = {key: normalize_level_cache_spare_slots(value)
                            for key, value in normalized.get(kind, {}).items()}
    if normalized.get('nextCacheHandle', 0x4000) == 0x4000 and normalized.get('nextDiskCacheToken', 1) == 1:
        normalized.pop('nextCacheHandle', None)
        normalized.pop('nextDiskCacheToken', None)
    return normalized


sys.addaudithook(evidence_write_guard)


class TurnDriverTest(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.managed = subprocess.Popen(['dotnet', str(ROOT / 'bin/Release/net10.0/CastleOfTheWinds.dll'),
                                        '--turn-driver'], stdin=subprocess.PIPE, stdout=subprocess.PIPE,
                                       stderr=subprocess.PIPE, text=True, cwd=ROOT)
        cls.traces = json.loads(gzip.decompress((ROOT / 'evidence/ghidra/default-creature-scheduler-episode-1.json.gz').read_bytes()))['traces']
        cls.thief_traces = json.loads(gzip.decompress((ROOT / 'evidence/ghidra/entity-thief-handler-episode-1.json.gz').read_bytes()))['traces']
        cls.troll_traces = json.loads(gzip.decompress((ROOT / 'evidence/ghidra/entity-gruesome-troll-episode-1.json.gz').read_bytes()))['traces']
        cls.phase_door_traces = json.loads(gzip.decompress((ROOT / 'evidence/ghidra/phase-cast-episode-1.json.gz').read_bytes()))['traces']
        cls.magic_arrow_traces = json.loads(gzip.decompress((ROOT / 'evidence/ghidra/magic-arrow-cast-episode-1.json.gz').read_bytes()))['traces']

    @classmethod
    def tearDownClass(cls):
        cls.managed.stdin.close()
        code = cls.managed.wait(timeout=10)
        error = cls.managed.stderr.read()
        cls.managed.stdout.close()
        cls.managed.stderr.close()
        if code:
            raise RuntimeError(error)

    def managed_step(self, request):
        self.managed.stdin.write(json.dumps(request, separators=(',', ':')) + '\n')
        self.managed.stdin.flush()
        response = json.loads(self.managed.stdout.readline())
        self.assertNotIn('error', response)
        return response

    def test_fountain_public_command_uses_phase_not_retained_shop_index(self):
        with gzip.open(ROOT/'evidence/ghidra/fountain-drink-episode-1.json.gz','rt') as stream:
            traces=json.load(stream)['traces']
        for index,trace in enumerate(traces):
            for shop in (0,7,65535):
                with self.subTest(index=index,name=trace['name'],shop=shop):
                    state=json.loads(json.dumps(trace['before']))
                    data=bytearray.fromhex(state['data']);self.assertEqual(data[0x4eb6],1)
                    struct.pack_into('<H',data,0x5ae,shop);state['data']=data.hex()
                    native,_=self.compare(dict(operation='fountain-drink',state=state,input=dict(
                        animationClockCentiseconds=list(range(0,102400,100)),localDateTime='1993-08-07T14:22:09+00:00')))
                    self.assertEqual(native['oracleContract'],'original-1088:2134-command-body')

    def test_fountain_next_level_award_waits_for_choice_before_depletion(self):
        with gzip.open(ROOT/'evidence/ghidra/fountain-drink-episode-1.json.gz','rt') as stream:
            source=next(t['before'] for t in json.load(stream)['traces'] if t['name']=='water-healing-fountain-removed')
        for level in (1,2,5,28,29):
            for all_learned in (False,True):
                state=json.loads(json.dumps(source));data=bytearray.fromhex(state['data'])
                index=data[0xce4+(data[0x4d1c]*64+data[0x4d1d])*3]
                handle=struct.unpack_from('<H',data,0x4960+index*2)[0]
                raw=bytearray.fromhex(state['records'][str(handle)]);raw[4]=(raw[4]&128)|25
                state['records'][str(handle)]=raw.hex();struct.pack_into('<H',data,0x4d04,level)
                if all_learned:
                    for spell in range(36):data[0x63a+spell*12+4]=1
                choices=[]
                if level<29:
                    tier=(level+1)>>1
                    for spell in range(32):
                        if data[0x63a+spell*12+2]>tier:break
                        if data[0x63a+spell*12+4]==255:choices.append(spell)
                state['data']=data.hex()
                for complete in (False,True):
                    with self.subTest(level=level,allLearned=all_learned,complete=complete):
                        decisions=[choices[0]] if choices and complete else []
                        native,managed=self.compare(dict(operation='fountain-drink',state=state,input=dict(spellChoices=decisions)))
                        self.assertEqual(native['pendingSpellChoice'],managed['pendingSpellChoice'])
                        if choices and not complete:
                            self.assertIsNotNone(native['pendingSpellChoice'])
                            self.assertEqual(native['state']['records'][str(handle)],state['records'][str(handle)])
                            self.assertEqual([draw['bound'] for draw in native['randomDraws']],[5,4])
                        else:
                            self.assertIsNone(native['pendingSpellChoice'])
                            self.assertEqual(native['randomDraws'][-1]['bound'],100)

    def test_fountain_spell_learning_and_life_drain_match_native(self):
        with gzip.open(ROOT/'evidence/ghidra/fountain-drink-episode-1.json.gz','rt') as stream:
            source=next(t['before'] for t in json.load(stream)['traces'] if t['name']=='water-healing-fountain-removed')
        for subtype in (12,26):
            for learned in (False,True):
                for level in (1,2,5,10):
                    with self.subTest(subtype=subtype,allLearned=learned,level=level):
                        state=json.loads(json.dumps(source));data=bytearray.fromhex(state['data'])
                        index=data[0xce4+(data[0x4d1c]*64+data[0x4d1d])*3]
                        handle=struct.unpack_from('<H',data,0x4960+index*2)[0]
                        raw=bytearray.fromhex(state['records'][str(handle)]);raw[4]=(raw[4]&128)|subtype
                        state['records'][str(handle)]=raw.hex()
                        if learned:
                            for spell in range(36):data[0x63a+spell*12+4]=1
                        factor=((struct.unpack_from('<H',data,0x4c60)[0]-1)*struct.unpack_from('<H',data,0xae)[0])&65535
                        experience=((((factor+30)&65535)<<level)-((factor+40)&65535)-1)&0xffffffff
                        struct.pack_into('<HII',data,0x4d04,level,experience,experience)
                        state['data']=data.hex()
                        self.compare(dict(operation='fountain-drink',state=state,input={}))

    def test_fountain_all_healing_tables_match_native(self):
        with gzip.open(ROOT/'evidence/ghidra/fountain-drink-episode-1.json.gz','rt') as stream:
            traces={t['name']:t['before'] for t in json.load(stream)['traces']}
        for category,subtype in ((5,1),(5,8),(5,12),(5,22),(9,1),(9,9),(9,14),(9,24)):
            for health,maximum in ((1,1),(1,100),(99,100),(100,100),(32760,32767)):
                with self.subTest(category=category,subtype=subtype,health=health,maximum=maximum):
                    name='healing-fountain-remains' if category==5 else 'water-healing-fountain-removed'
                    state=json.loads(json.dumps(traces[name]));data=bytearray.fromhex(state['data'])
                    index=data[0xce4+(data[0x4d1c]*64+data[0x4d1d])*3]
                    handle=struct.unpack_from('<H',data,0x4960+index*2)[0]
                    raw=bytearray.fromhex(state['records'][str(handle)]);raw[4]=(raw[4]&128)|subtype
                    state['records'][str(handle)]=raw.hex();struct.pack_into('<HH',data,0x4cfc,health,maximum)
                    state['data']=data.hex()
                    self.compare(dict(operation='fountain-drink',state=state,input=dict(animationClockCentiseconds=[0,100])))

    def test_fountain_attribute_tables_match_native(self):
        with gzip.open(ROOT/'evidence/ghidra/fountain-drink-episode-1.json.gz','rt') as stream:
            traces={t['name']:t['before'] for t in json.load(stream)['traces']}
        for category,start in ((5,13),(9,15)):
            for entry in range(8):
                for base,modifier in ((45,0),(20,-15),(120,7),(127,0)):
                    with self.subTest(category=category,entry=entry,base=base,modifier=modifier):
                        name='healing-fountain-remains' if category==5 else 'water-healing-fountain-removed'
                        state=json.loads(json.dumps(traces[name]));data=bytearray.fromhex(state['data'])
                        index=data[0xce4+(data[0x4d1c]*64+data[0x4d1d])*3]
                        handle=struct.unpack_from('<H',data,0x4960+index*2)[0]
                        raw=bytearray.fromhex(state['records'][str(handle)]);raw[4]=(raw[4]&128)|(start+entry)
                        state['records'][str(handle)]=raw.hex();attribute=entry%4
                        data[0x4ce8+attribute]=base;data[0x4cf0+attribute]=modifier&255
                        data[0x4cf4+attribute]=data[0x4cf8+attribute]=0;data[0x4cec+attribute]=max(0,min(100,base+modifier))
                        state['data']=data.hex()
                        self.compare(dict(operation='fountain-drink',state=state,input={}))

    def test_fountain_damage_tables_match_native_health_and_resistance_limits(self):
        with gzip.open(ROOT/'evidence/ghidra/fountain-drink-episode-1.json.gz','rt') as stream:
            traces={t['name']:t['before'] for t in json.load(stream)['traces']}
        for category,subtype in ((5,3),(5,11),(5,21),(9,3),(9,13),(9,23)):
            for health in (1,14,15,16,24,25,26,32767):
                for resistance in (-32768,-1,0,1,32767):
                    with self.subTest(category=category,subtype=subtype,health=health,resistance=resistance):
                        name='category5-type32-damage-remains' if category==5 else 'category9-type32-damage-resistant-removed'
                        state=json.loads(json.dumps(traces[name]));data=bytearray.fromhex(state['data'])
                        index=data[0xce4+(data[0x4d1c]*64+data[0x4d1d])*3]
                        handle=struct.unpack_from('<H',data,0x4960+index*2)[0]
                        raw=bytearray.fromhex(state['records'][str(handle)]);raw[4]=(raw[4]&128)|subtype
                        state['records'][str(handle)]=raw.hex()
                        struct.pack_into('<HH',data,0x4cfc,health,32767)
                        for slot in range(11):struct.pack_into('<h',data,0x4918+slot*2,resistance)
                        state['data']=data.hex()
                        self.compare(dict(operation='fountain-drink',state=state,input={}))

    def test_fountain_speed_and_fastness_tables_match_native(self):
        with gzip.open(ROOT/'evidence/ghidra/fountain-drink-episode-1.json.gz','rt') as stream:
            traces={t['name']:t['before'] for t in json.load(stream)['traces']}
        for category,subtype,effect in ((5,9,60),(9,10,60),(5,10,64),(9,11,64)):
            for initial in (0,50,65535):
                with self.subTest(category=category,subtype=subtype,initial=initial):
                    name='category5-speed-increase-remains' if category==5 else 'water-healing-fountain-removed'
                    state=json.loads(json.dumps(traces[name]));data=bytearray.fromhex(state['data'])
                    index=data[0xce4+(data[0x4d1c]*64+data[0x4d1d])*3]
                    handle=struct.unpack_from('<H',data,0x4960+index*2)[0]
                    raw=bytearray.fromhex(state['records'][str(handle)]);raw[4]=(raw[4]&128)|subtype
                    state['records'][str(handle)]=raw.hex()
                    offset=0x4d14 if effect==60 else 0x4d16
                    struct.pack_into('<H',data,offset,initial);state['data']=data.hex()
                    native,_=self.compare(dict(operation='fountain-drink',state=state,input={}))
                    self.assertEqual(struct.unpack_from('<H',bytes.fromhex(native['state']['data']),offset)[0],(initial+50)&65535)
                    self.compare(dict(operation='fountain-drink',state=native['state'],input={}))
                    expired,_=self.compare(dict(operation='player-expiry',state=native['state'],input=dict(elapsed=30)))
                    self.assertEqual(struct.unpack_from('<H',bytes.fromhex(expired['state']['data']),offset)[0],initial)

    def test_fountain_healing_animation_clock_and_disabled_paths(self):
        with gzip.open(ROOT/'evidence/ghidra/fountain-drink-episode-1.json.gz','rt') as stream:
            source=next(t['before'] for t in json.load(stream)['traces'] if t['name']=='healing-fountain-remains')
        for enabled,samples,draws in ((True,[0,100],301),(True,[0,0,100],601),
                                     (True,[8639990,8639990,100],601),(False,[0],1)):
            with self.subTest(enabled=enabled,samples=samples):
                state=json.loads(json.dumps(source));data=bytearray.fromhex(state['data'])
                struct.pack_into('<H',data,0xb6,int(enabled));state['data']=data.hex()
                native,_=self.compare(dict(operation='fountain-drink',state=state,input=dict(animationClockCentiseconds=samples)))
                self.assertEqual(len(native['randomDraws']),draws)

    def test_floor_pickup_public_command_uses_phase_not_retained_shop_index(self):
        with gzip.open(ROOT/'evidence/ghidra/floor-pickup-episode-1.json.gz','rt') as stream:
            traces=json.load(stream)['traces']
        for index,trace in enumerate(traces):
            for shop in (0,7,65535):
                with self.subTest(index=index,name=trace.get('name'),shop=shop):
                    state=json.loads(json.dumps(trace['before']))
                    state['nextHandle']=state.get('nextHandle',max(map(int,state['records']))+2)
                    data=bytearray.fromhex(state['data']);self.assertEqual(data[0x4eb6],1)
                    struct.pack_into('<H',data,0x5ae,shop);state['data']=data.hex()
                    native,_=self.compare(dict(operation='floor-pickup',state=state,input={}))
                    self.assertEqual(native['oracleContract'],'original-1038:04a4-pickup-28')

    def test_floor_free_hand_and_drop_use_phase_not_retained_shop_index(self):
        with gzip.open(ROOT/'evidence/ghidra/floor-pickup-episode-1.json.gz','rt') as stream:
            pickup=json.load(stream)['traces'][:12]
        with gzip.open(ROOT/'evidence/ghidra/player-two-handed-sword-episode-1.json.gz','rt') as stream:
            drops=json.load(stream)['itemDrops']
        cases=[('free-hand',trace,{}) for trace in pickup]+[('item-drop',trace,dict(handle=trace['item'])) for trace in drops]
        for operation,trace,inputs in cases:
            for shop in (0,7,65535):
                with self.subTest(operation=operation,name=trace.get('name'),shop=shop):
                    state=json.loads(json.dumps(trace['before']))
                    state['nextHandle']=state.get('nextHandle',max(map(int,state['records']))+2)
                    data=bytearray.fromhex(state['data']);self.assertEqual(data[0x4eb6],1)
                    struct.pack_into('<H',data,0x5ae,shop);state['data']=data.hex()
                    self.compare(dict(operation=operation,state=state,input=inputs),logical_heap_handles=True)

    def test_door_session_uses_phase_not_retained_shop_index(self):
        source=self.troll_traces[0]['before'];original=bytes.fromhex(source['data'])
        x,y=original[0x4d1d]+1,original[0x4d1c]
        for shop in (0,7,65535):
            for action,terrain in ((11,16),(11,17),(11,1),(22,17),(22,16),(22,1),(24,16),(24,17),(24,1)):
                with self.subTest(shop=shop,action=action,terrain=terrain):
                    state=json.loads(json.dumps(source));data=bytearray(original)
                    self.assertEqual(data[0x4eb6],1)
                    struct.pack_into('<H',data,0x5ae,shop)
                    cell=0xce2+(y*64+x)*3;data[cell]=terrain;data[cell+2]=0;state['data']=data.hex()
                    native,_=self.compare(dict(operation='queued-door',state=state,input=dict(action=action,x=x,y=y)))
                    self.assertEqual(native['oracleContract'],'original-1038:04a4-door-with-map-coordinate-0066-boundary')

    def test_cast_session_uses_phase_not_retained_shop_index(self):
        for shop in (0,7,65535):
            for index in (5,18,19,20):
                for mana,proceed in ((10,True),(0,False),(0,True)):
                    with self.subTest(shop=shop,index=index,mana=mana,proceed=proceed):
                        state=json.loads(json.dumps(self.traces[0]['before']));data=bytearray.fromhex(state['data'])
                        self.assertEqual(data[0x4eb6],1)
                        struct.pack_into('<H',data,0x5ae,shop);data[0x63e+index*12]=3
                        struct.pack_into('<HH',data,0x4d00,mana,10);state['data']=data.hex()
                        self.compare(dict(operation='spell-immediate',state=state,input=dict(index=index,proceed=proceed,
                                          animationClockCentiseconds=list(range(0,102400,100)),localDateTime='1993-08-07T14:22:09+00:00')))

    def test_ordinary_commands_use_phase_not_retained_shop_index(self):
        for shop in (0,7,65535):
            for wounded in (False,True):
                for operation,inputs in (('player-wait',dict(action=40)),('player-search',dict(action=42)),
                                         ('player-rest',dict(action=59)),('player-rest',dict(action=80))):
                    with self.subTest(shop=shop,wounded=wounded,operation=operation):
                        state=json.loads(json.dumps(self.traces[0]['before']));data=bytearray.fromhex(state['data'])
                        self.assertEqual(data[0x4eb6],1)
                        struct.pack_into('<H',data,0x5ae,shop)
                        maximum_health,maximum_mana=struct.unpack_from('<H',data,0x4cfe)[0],struct.unpack_from('<H',data,0x4d02)[0]
                        struct.pack_into('<H',data,0x4cfc,maximum_health-int(wounded))
                        struct.pack_into('<H',data,0x4d00,maximum_mana-int(wounded))
                        state['data']=data.hex()
                        native,_=self.compare(dict(operation=operation,state=state,input=inputs))
                        if operation=='player-rest':self.assertEqual(native['oracleContract'],'whole-native-1038:04a4-rest-59-80')

    def test_consumable_factory_explicit_subtype_rejection_and_rng(self):
        for kind,mode,subtype in ((1,2,1),(1,162,6),(1,2,6),(2,2,2),(2,162,2)):
            with self.subTest(kind=kind,mode=mode,subtype=subtype):
                native,_=self.compare(dict(operation='item-factory',state=self.traces[0]['before'],
                                         input=dict(kind=kind,subtype=subtype,mode=mode,depth=8)))
                if (kind,mode,subtype)==(1,2,1):self.assertEqual(native['randomDraws'],[])

    def test_consumable_factory_mode_aliases_and_all_original_subtypes(self):
        # Structurally contradictory native loops are checked as refusals separately.
        modes=tuple(range(16))+tuple(range(0x40,0x50))+(0x10,0x20,0x80,0x100)
        for kind,count in ((1,43),(2,39)):
            for mode in modes:
                if mode&6 and (mode&1 or kind==1 and mode&8):continue
                for subtype in range(count):
                    with self.subTest(kind=kind,mode=mode,subtype=subtype):
                        self.compare(dict(operation='item-factory',state=self.traces[0]['before'],
                                          input=dict(kind=kind,subtype=subtype,mode=mode,depth=8)))
            for mode in (1,65,129,0xfff9):
                for subtype in (count,255,256,0xffff):
                    with self.subTest(kind=kind,plainMode=mode,ignoredSubtype=subtype):
                        self.compare(dict(operation='item-factory',state=self.traces[0]['before'],
                                          input=dict(kind=kind,subtype=subtype,mode=mode,depth=8)))

    def test_consumable_factory_selection_depth_limits_and_ordered_rng(self):
        for seed in (0,1,7,65535,0x12345678,0xffffffff):
            for kind in (1,2):
                for mode in (0,2,4,8):
                    for subtype in (0,1,6 if kind==1 else 2):
                        for depth in (0,1,7,32768,65535):
                            # At depth0 this original potion loop has no valuable reachable choice.
                            if kind==1 and mode==4 and depth==0 and subtype in (0,6):continue
                            with self.subTest(seed=seed,kind=kind,mode=mode,subtype=subtype,depth=depth):
                                state=dict(self.traces[0]['before']);data=bytearray.fromhex(state['data'])
                                struct.pack_into('<I',data,0x4eb2,seed);state['data']=data.hex()
                                self.compare(dict(operation='item-factory',state=state,
                                                  input=dict(kind=kind,subtype=subtype,mode=mode,depth=depth)))

    def test_weapon_factory_mode_bits_and_all_native_subtypes(self):
        # Exhaust the five mode bits read by23ea/2686, plus ignored high bits.
        modes=tuple(range(16))+tuple(range(0x40,0x50))+(0x10,0x20,0x80,0x100,0xffff)
        for mode in modes:
            for subtype in range(18):
                for depth in (0,8,0xffff):
                    with self.subTest(mode=mode,subtype=subtype,depth=depth):
                        self.compare(dict(operation='item-factory',state=self.traces[0]['before'],
                                          input=dict(kind=6,subtype=subtype,mode=mode,depth=depth)))

    def test_weapon_factory_enchantment_limits_and_ordered_rng(self):
        outcomes=set();counts=set();special=set()
        for seed in (0,1,2,3,7,31,255,256,65535,0x12345678,0x7fffffff,0xffffffff):
            for mode in (0,6,8):
                for depth in (1,4,7,8,14,15,24,25,32758,32768,65535):
                    with self.subTest(seed=seed,mode=mode,depth=depth):
                        state=dict(self.traces[0]['before']);data=bytearray.fromhex(state['data'])
                        struct.pack_into('<I',data,0x4eb2,seed);state['data']=data.hex()
                        native,_=self.compare(dict(operation='item-factory',state=state,
                                                 input=dict(kind=6,subtype=1,mode=mode,depth=depth)))
                        item=bytes.fromhex(native['state']['records'][str(native['result'])])
                        outcomes.add(item[9]&6);counts.add(item[10]&15)
                        special.update(struct.unpack_from('<H',item,12+i*10)[0]&0x3ff for i in range(item[10]&15))
        self.assertTrue({0,2,4}.issubset(outcomes),'Cover plain, blessed and cursed weapons')
        self.assertGreaterEqual(max(counts),5,'Cover combined distributed and special enchantments')
        self.assertGreater(len(special),8,'Cover varied enchantment callbacks, not just final RNG')

    def test_armor_factory_all_mode_bits_and_original_subtypes(self):
        modes=tuple(range(32))+tuple(range(0x40,0x60))+(0x20,0x80,0xa2,0x100,0xffff)
        for kind,count in ((7,11),(8,14),(9,9)):
            for mode in modes:
                for subtype in range(count):
                    with self.subTest(kind=kind,mode=mode,subtype=subtype):
                        native,_=self.compare(dict(operation='item-factory',state=self.traces[0]['before'],
                                                 input=dict(kind=kind,subtype=subtype,mode=mode,depth=8)))
                        item=bytes.fromhex(native['state']['records'][str(native['result'])])
                        if kind==9 and subtype in (5,6,7,8):
                            self.assertEqual(native['randomDraws'],[])
                            self.assertEqual(item[9]&6,2)
                            if subtype==8:
                                self.assertEqual(struct.unpack_from('<I',item,2)[0],1000000)
                                self.assertEqual([struct.unpack_from('<H',item,12+i*10)[0]&0x3ff for i in range(item[10]&15)],
                                                 [56,93,35,36,37])
                        if kind==8 and subtype==13 and mode&1:
                            self.assertEqual(struct.unpack_from('<I',item,2)[0],200000)

    def test_armor_factory_probability_word_limits_and_ordered_rng(self):
        for seed in (0,1,7,65535,0x12345678,0xffffffff):
            for kind in (7,8,9):
                for mode in (0,4,8,20):
                    for depth in (0,6,7,14,15,21845,21846,32757,32758,32759,43690,43691,65525,65526,65535):
                        with self.subTest(seed=seed,kind=kind,mode=mode,depth=depth):
                            state=dict(self.traces[0]['before']);data=bytearray.fromhex(state['data'])
                            struct.pack_into('<I',data,0x4eb2,seed);state['data']=data.hex()
                            self.compare(dict(operation='item-factory',state=state,
                                              input=dict(kind=kind,subtype=1,mode=mode,depth=depth)))
        for kind in (7,8,9):
            for seed in (0,1,7,65535,0x12345678,0xffffffff):
                for mode in (0,2,64):
                    for depth in (0,7,65535):
                        with self.subTest(selectionKind=kind,seed=seed,mode=mode,depth=depth):
                            state=dict(self.traces[0]['before']);data=bytearray.fromhex(state['data'])
                            struct.pack_into('<I',data,0x4eb2,seed);state['data']=data.hex()
                            self.compare(dict(operation='item-factory',state=state,
                                              input=dict(kind=kind,subtype=0,mode=mode,depth=depth)))

    def test_armor_factory_forced_callbacks_skip_native_chance_draws(self):
        for kind in (7,8,9):
            for mode in (4,12,20,28,31):
                with self.subTest(kind=kind,mode=mode):
                    native,_=self.compare(dict(operation='item-factory',state=self.traces[0]['before'],
                                              input=dict(kind=kind,subtype=1,mode=mode,depth=0)))
                    bounds=[draw['bound'] for draw in native['randomDraws']]
                    expected=[] if mode&1 else [3,5 if mode&16 else 100] if kind==7 else [3]
                    self.assertEqual(bounds,expected)
                    item=bytes.fromhex(native['state']['records'][str(native['result'])])
                    self.assertEqual(item[1],1) # Plain mode suppresses enchantment without resetting subtype.
                    if mode&8 and not mode&1:
                        self.assertEqual(item[9]&6,4);self.assertEqual(struct.unpack_from('<I',item,2)[0],0)
        state=dict(self.traces[0]['before']);data=bytearray.fromhex(state['data'])
        struct.pack_into('<I',data,0x4eb2,0xffffffff);state['data']=data.hex()
        native,_=self.compare(dict(operation='item-factory',state=state,input=dict(kind=7,subtype=1,mode=16,depth=0)))
        self.assertEqual([draw['bound'] for draw in native['randomDraws']],[100])
        self.assertEqual(bytes.fromhex(native['state']['records'][str(native['result'])])[10]&15,1)

    def test_kind3_factory_mode_bits_subtypes_and_original_retry_groups(self):
        modes=tuple(range(16))+tuple(range(0x40,0x50))+(0x10,0x20,0x80,0xa2,0x100,0x8000)
        for mode in modes:
            # Original212e cannot return when these masks demand both retry classes.
            if mode&6 and mode&9:continue
            for subtype in range(20):
                for depth in (0,1,8,0xffff):
                    # Original2a26 returns0 at depth0 without bit2's remap.
                    if depth==0 and mode&6==4 and subtype in (0,6,7,12,15):continue
                    with self.subTest(mode=mode,subtype=subtype,depth=depth):
                        self.compare(dict(operation='item-factory',state=self.traces[0]['before'],
                                          input=dict(kind=3,subtype=subtype,mode=mode,depth=depth)))
        for mode in (1,8,9,65,72,73,0xfff8,0xfff9):
            for subtype in (20,255,256,0xffff):
                for depth in (0,8):
                    with self.subTest(overrideMode=mode,ignoredSubtype=subtype,depth=depth):
                        self.compare(dict(operation='item-factory',state=self.traces[0]['before'],
                                          input=dict(kind=3,subtype=subtype,mode=mode,depth=depth)))

    def test_kind3_factory_charge_limits_and_ordered_rng(self):
        for seed in (0,1,7,65535,0x12345678,0xffffffff):
            for mode in (0,2,4,8):
                for subtype in (0,7,19):
                    for depth in (0,1,7,32768,65535):
                        if mode==4 and depth==0 and subtype in (0,7):continue
                        with self.subTest(seed=seed,mode=mode,subtype=subtype,depth=depth):
                            state=dict(self.traces[0]['before']);data=bytearray.fromhex(state['data'])
                            struct.pack_into('<I',data,0x4eb2,seed);state['data']=data.hex()
                            native,_=self.compare(dict(operation='item-factory',state=state,
                                                      input=dict(kind=3,subtype=subtype,mode=mode,depth=depth)))
                            item=bytes.fromhex(native['state']['records'][str(native['result'])])
                            if item[1]==7:self.assertEqual(struct.unpack_from('<HH',item,28),(0xffff,0xffff))

    def test_staff_factory_mode_precedence_matches_native(self):
        for mode in tuple(range(16))+tuple(range(0x40,0x50))+(0xa2,0x100,0xffff):
            for depth in (0,8,0xffff):
                for subtype in range(7):
                    with self.subTest(mode=mode,depth=depth,subtype=subtype):
                        self.compare(dict(operation='item-factory',state=self.traces[0]['before'],
                                          input=dict(kind=4,subtype=subtype,mode=mode,depth=depth)))
        for mode in (1,8,9,0xffff):
            for subtype in (7,255,256,0xffff):
                with self.subTest(mode=mode,ignoredSubtype=subtype):
                    self.compare(dict(operation='item-factory',state=self.traces[0]['before'],
                                      input=dict(kind=4,subtype=subtype,mode=mode,depth=8)))

    def test_staff_factory_selection_and_charges_match_varied_rng(self):
        for seed in (0,1,2,3,7,31,255,256,65535,0x12345678,0x7fffffff,0xffffffff):
            for mode in (0,4,8):
                for subtype in (0,3):
                    with self.subTest(seed=seed,mode=mode,subtype=subtype):
                        state=json.loads(json.dumps(self.traces[0]['before']));data=bytearray.fromhex(state['data'])
                        struct.pack_into('<I',data,0x4eb2,seed);state['data']=data.hex()
                        self.compare(dict(operation='item-factory',state=state,
                                          input=dict(kind=4,subtype=subtype,mode=mode,depth=16)))

    def test_fixed_record_factory_kinds17_and19_match_native(self):
        # Constructors ignore mode/depth and narrow the subtype only at storage.
        for kind in (17,19):
            for mode in (0,1,6,64,0xffff):
                for depth in (0,7,0xffff):
                    for subtype in (0,1,255,256,257,0xffff):
                        with self.subTest(kind=kind,mode=mode,depth=depth,subtype=subtype):
                            self.compare(dict(operation='item-factory',state=self.traces[0]['before'],
                                              input=dict(kind=kind,subtype=subtype,mode=mode,depth=depth)))

    def test_kind20_factory_preserves_word_branch_before_byte_storage(self):
        for mode in (0,1,6,64,0xffff):
            for depth in (0,7,0xffff):
                for subtype in (0,1,2,255,256,257,0x8001,0xffff):
                    with self.subTest(mode=mode,depth=depth,subtype=subtype):
                        native,_=self.compare(dict(operation='item-factory',state=self.traces[0]['before'],
                                                   input=dict(kind=20,subtype=subtype,mode=mode,depth=depth)))
                        record=bytes.fromhex(native['state']['records'][str(native['result'])])
                        self.assertEqual(record[1],subtype&255)
                        self.assertEqual(struct.unpack_from('<H',record,16)[0],2 if subtype==1 else 5)

    def test_amulet_factory_mode_bits_and_depth_match_native(self):
        # Development operand matrix, not a replacement reservation or a capture.
        modes=tuple(range(16))+(0x40,0x48,0x80,0xa2,0x100,0xffff)
        for mode in modes:
            for subtype in range(11):
                for depth in (4,7,8,0xffff):
                    with self.subTest(mode=mode,subtype=subtype,depth=depth):
                        self.compare(dict(operation='item-factory',state=self.traces[0]['before'],
                                          input=dict(kind=5,subtype=subtype,mode=mode,depth=depth)))
        for subtype in (11,255,0x100,0xffff):
            with self.subTest(ignoredSubtype=subtype):
                self.compare(dict(operation='item-factory',state=self.traces[0]['before'],
                                  input=dict(kind=5,subtype=subtype,mode=1,depth=7)))

    def test_amulet_factory_curse_roll_and_selection_rng_match_native(self):
        outcomes=set()
        for seed in (0,1,2,3,7,31,255,256,65535,0x12345678,0x7fffffff,0xffffffff):
            for subtype in (0,2,10):
                state=json.loads(json.dumps(self.traces[0]['before']));data=bytearray.fromhex(state['data'])
                struct.pack_into('<I',data,0x4eb2,seed);state['data']=data.hex()
                native,_=self.compare(dict(operation='item-factory',state=state,
                                         input=dict(kind=5,subtype=subtype,mode=0,depth=7)))
                created=bytes.fromhex(native['state']['records'][str(native['result'])])
                if created[1]:outcomes.add(bool(created[9]&4))
        self.assertEqual(outcomes,{False,True},'The varied-input matrix must cover both curse-roll outcomes')

    def test_loaded_empty_player_expiry_queue_matches_native(self):
        for insert_duration in (None,5,20):
            with self.subTest(insertDuration=insert_duration):
                state=json.loads(json.dumps(self.traces[0]['before']));data=bytearray.fromhex(state['data'])
                handle=state['nextHandle'];state['nextHandle']=handle+2
                struct.pack_into('<H',data,0x4ce6,handle)
                struct.pack_into('<5H',data,0x4e1e,*( (0,0,0,0,0) if insert_duration is None else (10,1,1,0,0)))
                state['data']=data.hex();state['records'][str(handle)]=(bytes(4)+bytes(range(4,14))).hex()
                request=(dict(operation='player-expiry',state=state,input=dict(elapsed=1)) if insert_duration is None else
                         dict(operation='queue-effect-insert',state=state,input=dict(duration=insert_duration,type=1,parameter=1,arg0=0,arg1=0)))
                self.compare(request)

    def test_omitted_operation_keeps_default_turn_protocol(self):
        request=dict(state=self.traces[0]['before'],input=dict(elapsed=1,stop=False))
        explicit=self.managed_step(dict(request,operation='turn'))
        self.assertEqual(self.managed_step(request),explicit)

    def compare_cursor_projection(self, request):
        global DENY_EVIDENCE_WRITES
        DENY_EVIDENCE_WRITES=True
        try:native=step(request)
        finally:DENY_EVIDENCE_WRITES=False
        managed=self.managed_step(request)
        self.assertEqual(native['oracleContract'],'original-1058:0066-with-declared-Win16-host')
        self.assertEqual(native['nativeProjectionEntries'],1)
        self.assertEqual(native['result'],managed['result'])
        self.assertEqual(native['cursorProjection'],managed['cursorProjection'])
        inputs=request['input'];client=[(inputs['screenPoint'][i]-inputs['clientOrigin'][i]+32768)%65536-32768 for i in range(2)]
        self.assertEqual(native['cursorHostCalls'],[dict(api='GetCursorPos',point=inputs['screenPoint']),dict(api='ScreenToClient',window=0x1234,point=client)])
        for outcome in (native,managed):
            self.assertEqual(outcome['randomDraws'],[]);self.assertEqual(outcome['messages'],[])
            self.assertEqual(bytes.fromhex(outcome['state']['data'])[:0x6000],bytes.fromhex(request['state']['data'])[:0x6000])
            for field in ('records','nextHandle'):self.assertEqual(outcome['state'][field],request['state'][field],field)
        self.assertEqual(managed['evidenceReads'],[])
        return native,managed

    def test_reserved_cursor_projection_host_vectors_match_native(self):
        protocol=json.loads((ROOT/'analysis/recovery/episode-1-cursor-projection-protocol.json').read_text())
        for case in protocol['heldOutCases']:
            with self.subTest(case=case['id']):
                state=json.loads(json.dumps(self.traces[0]['before']));data=bytearray.fromhex(state['data'])
                for offset,value in ((0x412c,case['clientSize'][0]),(0x412e,case['clientSize'][1]),(0x3d84,case['viewOrigin'][0]),(0x4be8,case['viewOrigin'][1]),(0x4eae,0x1234)):
                    struct.pack_into('<H',data,offset,value)
                state['data']=data.hex()
                self.compare_cursor_projection(dict(operation='cursor-to-map',state=state,input=dict(screenPoint=case['screenPoint'],clientOrigin=case['clientOrigin'])))

    def test_cursor_projection_original_instructions_signed_bounds_and_wrapping(self):
        wrap=lambda value:(value+32768)%65536-32768
        for width,height in ((0,64),(1,1),(32,64),(256,120),(32767,32767),(32768,64),(65535,65535)):
            points=[[-1,0],[0,-1],[0,0],[31,31],[32,32],[wrap(width-1),0],[wrap(width),0],[0,wrap(height-1)],[0,wrap(height)],[32767,32767]]
            for view in ([0,0],[65530,32760]):
                for origin in ([0,0],[-30000,31000]):
                    for point in points:
                        with self.subTest(size=[width,height],view=view,origin=origin,client=point):
                            state=json.loads(json.dumps(self.traces[5]['before']));data=bytearray.fromhex(state['data'])
                            for offset,value in ((0x412c,width),(0x412e,height),(0x3d84,view[0]),(0x4be8,view[1]),(0x4eae,0x1234)):
                                struct.pack_into('<H',data,offset,value)
                            state['data']=data.hex();screen=[wrap(point[i]+origin[i]) for i in range(2)]
                            self.compare_cursor_projection(dict(operation='cursor-to-map',state=state,input=dict(screenPoint=screen,clientOrigin=origin)))

    def test_reserved_examine_actual_host_caller_states_match_native(self):
        reservation=json.loads((ROOT/'analysis/recovery/episode-1-cursor-projection-protocol.json').read_text())['integrationReservation']
        for case in reservation['cases']:
            for stage in reservation['stages']:
                with self.subTest(case=case['id'],stage=stage):
                    state=json.loads(json.dumps(self.traces[case['traceIndex']]['before']));data=bytearray.fromhex(state['data'])
                    for offset,value in ((0x412c,case['clientSize'][0]),(0x412e,case['clientSize'][1]),(0x4eae,0x1234),(0x32c,case['queuedAction']),(0x32e,case['queuedTime'])):
                        struct.pack_into('<H',data,offset,value)
                    if case['point']=='player-center':
                        client=[(data[0x4d1d]-struct.unpack_from('<H',data,0x3d84)[0])*32+16,(data[0x4d1c]-struct.unpack_from('<H',data,0x4be8)[0])*32+16]
                    else:client=[-1,0]
                    origin=case['clientOrigin'];screen=[client[i]+origin[i] for i in range(2)];state['data']=data.hex()
                    native,_=self.compare(dict(operation='player-examine-host',state=state,input=dict(stage=stage,screenPoint=screen,clientOrigin=origin)))
                    self.assertEqual(native['nativeProjectionEntries'],int(stage=='resolve'))
                    print('EXAMINE_HOST_RESERVED_RESULT '+json.dumps(dict(id=case['id'],stage=stage,outcome='matched',rngDraws=len(native['randomDraws']))))

    def test_examine_actual_host_dispatch_preserves_queued_tail_and_capture(self):
        for queued in (False,True):
            for capture in (0,7):
                for stage in ('begin','cancel','resolve'):
                    points=([[-1,0],[0,0],[1535,1279],[1536,0],[0,1280],[25*32+16,19*32+16]] if stage=='resolve' else [[16,16]])
                    for point in points:
                        with self.subTest(queued=queued,capture=capture,stage=stage,client=point):
                            state=json.loads(json.dumps(self.traces[5]['before']));data=bytearray.fromhex(state['data'])
                            for offset,value in ((0x412c,1536),(0x412e,1280),(0x4eae,0x1234),(0x98,capture),(0x32c,0x39 if queued else 0),(0x32e,9 if queued else 0)):
                                struct.pack_into('<H',data,offset,value)
                            state['data']=data.hex();origin=[-240,140];screen=[point[i]+origin[i] for i in range(2)]
                            native,_=self.compare(dict(operation='player-examine-host',state=state,input=dict(stage=stage,screenPoint=screen,clientOrigin=origin)))
                            self.assertEqual(native['nativeProjectionEntries'],int(stage=='resolve'))
                            self.assertTrue(native['cursorContract']['wholeHostInput']);self.assertFalse(native['cursorContract']['windowMessageLoop'])
                            self.assertEqual([call['api'] for call in native['cursorHostCalls']],['GetCursorPos','ScreenToClient'] if stage=='resolve' else [])

    def test_queued_item_cancel_clears_owned_spell_target_without_pointer(self):
        for subtype in (1,2):
            with self.subTest(subtype=subtype):
                state,handle=self.inventory_transfer_state(3,subtype)
                state=step(dict(operation='inventory-transfer',state=state,input=dict(handle=handle,destination='hand')))['state']
                data=bytearray.fromhex(state['data']);struct.pack_into('<H',data,0x32c,0x15);state['data']=data.hex()
                native,_=self.compare(dict(operation='item-use-command',state=state,input=dict(selectionIndex=7)))
                after=bytes.fromhex(native['state']['data'])
                self.assertEqual(struct.unpack_from('<H',after,0x32a)[0],0);self.assertEqual(struct.unpack_from('<H',after,0x830)[0],65535)
                self.assertIn('Command Aborted.',native['messages'])

    def test_queued_examine_without_host_pointer_refuses_whole_item_atomically(self):
        state,handle=self.inventory_transfer_state(1,0)
        state=step(dict(operation='inventory-transfer',state=state,input=dict(handle=handle,destination='hand')))['state']
        data=bytearray.fromhex(state['data']);struct.pack_into('<H',data,0x32c,0x1a);state['data']=data.hex()
        refused=self.managed_step(dict(operation='item-use-command',state=state,input=dict(selectionIndex=7)))
        self.assertIn('current host client pointer',refused['unsupported'])
        for field in ('data','records','nextHandle'):self.assertEqual(refused['state'][field],state[field],field)
        self.assertEqual(refused['randomDraws'],[]);self.assertEqual(refused['messages'],[]);self.assertEqual(refused['evidenceReads'],[])

    def test_examine_native_target_lifecycle_characterization(self):
        source=json.loads(json.dumps(self.traces[5]['before']))
        before=bytes.fromhex(source['data'])
        def native(stage,target=None):
            inputs=dict(stage=stage)
            if target is not None:inputs['target']=target
            result=step(dict(operation='player-examine',state=source,input=inputs))
            self.assertEqual(result['oracleContract'],'whole-native-1038:04a4-examine-19-1a-15')
            self.assertFalse(result['cursorContract']['wholeHostInput'])
            self.assertFalse(result['cursorContract']['original0066Executed'])
            self.assertEqual(result['randomDraws'],[])
            self.assertEqual(result['state']['records'],source['records'])
            after=bytes.fromhex(result['state']['data'])
            self.assertEqual(after[0x4cec:0x4d2e],before[0x4cec:0x4d2e])
            return result,after
        begin,data=native('begin')
        self.assertEqual(begin['messages'],['Command Pending: Look...'])
        self.assertEqual(struct.unpack_from('<H',data,0x32a)[0],0x1a)
        cancel,data=native('cancel')
        self.assertEqual(cancel['messages'],['Command Pending: Look...','Command Aborted.'])
        self.assertEqual(struct.unpack_from('<H',data,0x32a)[0],0)
        target=[before[0x4d1d],before[0x4d1c]]
        resolved,data=native('resolve',target)
        self.assertEqual(resolved['messages'],['Command Pending: Look...',"You haven't seen that location!"])
        self.assertEqual(struct.unpack_from('<H',data,0x32a)[0],0)
        right,bottom=struct.unpack_from('<H',before,0x4dde)[0],struct.unpack_from('<H',before,0x3cf6)[0]
        for point in ([right,target[1]],[target[0],bottom]):
            with self.subTest(outside=point):
                refused,data=native('resolve',point)
                self.assertEqual(refused['messages'],['Command Pending: Look...'])
                self.assertEqual(refused['examineBeeps'],[0])
                self.assertEqual(struct.unpack_from('<H',data,0x32a)[0],0x1a)

    def test_examine_shared_rule_development_lifecycle_and_descriptions(self):
        source=json.loads(json.dumps(self.traces[5]['before']))
        data=bytearray.fromhex(source['data']);player=[data[0x4d1d],data[0x4d1c]]
        for stage,target in (('begin',None),('cancel',None),('resolve',player),('resolve',[48,19]),('resolve',[25,40])):
            with self.subTest(stage=stage,target=target):
                inputs=dict(stage=stage)
                if target is not None:inputs['target']=target
                self.compare(dict(operation='player-examine',state=source,input=inputs))
        cell=0xce2+3*(64*player[1]+player[0]);data[cell+1]|=2;source['data']=data.hex()
        self.compare(dict(operation='player-examine',state=source,input=dict(target=player)))
        state=json.loads(json.dumps(self.traces[0]['before']));data=bytearray.fromhex(state['data']);target=[19,19]
        cell=0xce2+3*(64*target[1]+target[0]);data[cell+1]|=6;index=data[cell+2]
        obj=struct.unpack_from('<H',data,0x4960+2*index)[0];actor=struct.unpack_from('<H',bytes.fromhex(state['records'][str(obj)]))[0]
        original=bytes.fromhex(state['records'][str(actor)]);maximum=struct.unpack_from('<H',original,4)[0]
        for health in sorted({1,maximum//2,maximum}):
            with self.subTest(health=health):
                entity=bytearray(original);struct.pack_into('<H',entity,2,health);state['records'][str(actor)]=entity.hex();state['data']=data.hex()
                self.compare(dict(operation='player-examine',state=state,input=dict(target=target)))

    def test_examine_terrain_trap_story_and_floor_item_descriptions(self):
        source,target,cell,index=self.disarm_state()
        obj=struct.unpack_from('<H',bytes.fromhex(source['data']),0x4960+2*index)[0]
        for terrain in range(136):
            for hidden in (False,True) if terrain in (0x22,0x23,0x24) else (False,):
                with self.subTest(terrain=terrain,hidden=hidden):
                    state=json.loads(json.dumps(source));data=bytearray.fromhex(state['data'])
                    data[cell]=terrain;data[cell+1]=2|(0x10 if hidden else 0);state['data']=data.hex()
                    self.compare(dict(operation='player-examine',state=state,input=dict(target=target)))
        state=json.loads(json.dumps(source));data=bytearray.fromhex(state['data']);data[cell+1]|=2
        record=bytearray.fromhex(state['records'][str(obj)]);record[5]=0x2c;struct.pack_into('<H',record,6,0x406)
        state['records'][str(obj)]=record.hex();state['data']=data.hex()
        self.compare(dict(operation='player-examine',state=state,input=dict(target=target)))
        state=json.loads(json.dumps(self.traces[5]['before']));data=bytearray.fromhex(state['data']);target=[18,19]
        data[0xce3+3*(target[1]*64+target[0])]|=2;state['data']=data.hex()
        native,_=self.compare(dict(operation='player-examine',state=state,input=dict(target=target)))
        self.assertGreater(len(native['messages']),3,'Existing floor item was not described')

    def test_examine_all_shipped_species_health_descriptions(self):
        env=turn_driver.runpy.run_path(str(ROOT/'analysis/native_episode_one.py'))
        table=env['segments'][19]['original'];count=struct.unpack_from('<H',table,0x99c+32)[0]+struct.unpack_from('<H',table,0x276+32)[0]
        source=json.loads(json.dumps(self.traces[0]['before']));data=bytearray.fromhex(source['data']);target=[19,19]
        cell=0xce2+3*(64*target[1]+target[0]);data[cell+1]|=6
        obj=struct.unpack_from('<H',data,0x4960+2*data[cell+2])[0];actor=struct.unpack_from('<H',bytes.fromhex(source['records'][str(obj)]))[0]
        covered=[]
        for species in range(count):
            pointer=struct.unpack_from('<H',table,0xa96+2*species)[0]
            if not pointer:continue
            entity=bytearray(table[pointer:pointer+34+4*table[pointer+18]])
            struct.pack_into('<HH',entity,2,7,10);entity[22:24]=bytes((target[1],target[0]))
            state=json.loads(json.dumps(source));state['data']=data.hex();state['records'][str(actor)]=entity.hex()
            with self.subTest(species=species):self.compare(dict(operation='player-examine',state=state,input=dict(target=target)))
            covered.append(species)
        self.assertEqual(len(covered),51)

    def test_examine_visible_detected_and_hidden_creature_prefixes(self):
        for trace,target,flags,reveal,prefix in ((0,[19,19],0,False,'You see:'),(5,[19,19],0,True,'You detect:'),(5,[19,19],2,False,'Your map shows:'),(5,[19,19],2,True,'Your map shows:')):
            with self.subTest(trace=trace,flags=flags,reveal=reveal):
                state=json.loads(json.dumps(self.traces[trace]['before']));data=bytearray.fromhex(state['data'])
                data[0xce3+3*(target[1]*64+target[0])]=flags;struct.pack_into('<H',data,0x4942,int(reveal));state['data']=data.hex()
                native,_=self.compare(dict(operation='player-examine',state=state,input=dict(target=target)))
                self.assertEqual(native['messages'][1],prefix)

    def test_examine_queued_time_continuations(self):
        for duration in (0,1,50):
            for stage in ('begin','cancel','resolve'):
                with self.subTest(duration=duration,stage=stage):
                    state=json.loads(json.dumps(self.traces[5]['before']));data=bytearray.fromhex(state['data'])
                    struct.pack_into('<HH',data,0x32c,0x39,duration);state['data']=data.hex()
                    self.compare(dict(operation='player-examine',state=state,input=dict(stage=stage,target=[data[0x4d1d],data[0x4d1c]])))

    def test_examine_reserved_unchanged_native_states(self):
        protocol=json.loads((ROOT/'analysis/recovery/episode-1-examine-protocol.json').read_text())
        self.assertEqual(protocol['heldOutTraceIndices'],[31,59,83,107,139,167,193,227])
        outcomes=[]
        for trace in protocol['heldOutTraceIndices']:
            source=json.loads(json.dumps(self.traces[trace]['before']));data=bytes.fromhex(source['data'])
            targets={'player':[data[0x4d1d],data[0x4d1c]]}
            width,height=struct.unpack_from('<H',data,0x482)[0],struct.unpack_from('<H',data,0x480)[0]
            for y in range(height):
                for x in range(width):
                    index=data[0xce4+3*(y*64+x)]
                    if not index:continue
                    handle=struct.unpack_from('<H',data,0x4960+2*index)[0]
                    if not handle:continue
                    obj=bytes.fromhex(source['records'][str(handle)])
                    if struct.unpack_from('<H',obj)[0] and 'creature' not in targets:targets['creature']=[x,y]
                    if struct.unpack_from('<H',obj,2)[0] and 'items' not in targets:targets['items']=[x,y]
            for kind in ('player','creature','items'):
                if kind not in targets:
                    outcomes.append(dict(trace=trace,target=kind,status='absent-no-substitution'));continue
                with self.subTest(trace=trace,target=kind):
                    self.compare(dict(operation='player-examine',state=source,input=dict(target=targets[kind])))
                outcomes.append(dict(trace=trace,target=kind,status='compared'))
            self.compare(dict(operation='player-examine',state=source,input=dict(stage='cancel')))
        print('EXAMINE_RESERVED_OUTCOMES '+json.dumps(outcomes))

    def sort_pack_source(self,random_state=None):
        state=json.loads(json.dumps(self.traces[5]['before']))
        if random_state is not None:
            data=bytearray.fromhex(state['data']);struct.pack_into('<I',data,0x4eb2,random_state);state['data']=data.hex()
        attachments=[]
        producers=[(kind,0) for kind in range(1,17)] if random_state is not None else [(5,0),(1,7),(2,3),(1,0),(1,7),(1,16),(5,0)]
        for kind,subtype in producers:
            made=step(dict(operation='item-factory',state=state,input=dict(kind=kind,subtype=subtype,mode=64,depth=3,attachToBag=True,allowAttachFailure=True)))
            attachments.append(dict(kind=kind,attached=made['factoryAttachment']));state=made['state']
        self.sort_pack_attachments=attachments
        data=bytearray.fromhex(state['data']);player=struct.unpack_from('<H',data,0x4dea)[0]
        bag=struct.unpack_from('<H',bytes.fromhex(state['records'][str(player)]),0x6c)[0]
        raw=bytearray.fromhex(state['records'][str(bag)]);count=struct.unpack_from('<H',raw,36)[0]
        slots=[raw[40+i*5:45+i*5] for i in range(count)]
        for i,slot in enumerate(reversed(slots)):
            if random_state is None:slot[:3]=bytes((i+1,18,i+3))
            raw[40+i*5:45+i*5]=slot
        state['records'][str(bag)]=raw.hex()
        struct.pack_into('<H',data,0x4cbc,3)
        for i,owner in enumerate((bag,player,bag)):
            struct.pack_into('<H',data,0x4b60+i*17,0x911+i);struct.pack_into('<H',data,0x4b6f+i*17,owner)
        state['data']=data.hex();return state,bag

    def test_sort_pack_native_command_matches_shared_rule(self):
        state,bag=self.sort_pack_source()
        native,managed=self.compare(dict(operation='sort-pack',state=state,input={}))
        self.assertEqual(native['sortInvalidatedWindows'],[0x911,0x913]);self.assertEqual(native['sortInvalidatedWindows'],managed['sortInvalidatedWindows'])
        self.assertEqual(native['randomDraws'],[])
        again,_=self.compare(dict(operation='sort-pack',state=native['state'],input={}))
        self.assertEqual(bytes.fromhex(native['state']['data'])[:0x6000],bytes.fromhex(again['state']['data'])[:0x6000])
        for field in ('records','nextHandle','levelCaches'):self.assertEqual(native['state'].get(field),again['state'].get(field))

    def test_sort_pack_fixed_empty_and_knowledge_modes(self):
        source,bag=self.sort_pack_source()
        for mode in ('unknown','record-known','shared-known','fixed','empty','missing'):
            with self.subTest(mode=mode):
                state=json.loads(json.dumps(source));data=bytearray.fromhex(state['data']);raw=bytearray.fromhex(state['records'][str(bag)])
                data[0x3d6c:0x3d80]=bytes(20);data[0x4100:0x4104]=bytes(4);data[0x3d81:0x3d84]=bytes(3)
                for index in range(struct.unpack_from('<H',raw,36)[0]):
                    handle=struct.unpack_from('<H',raw,43+index*5)[0];item=bytearray.fromhex(state['records'][str(handle)])
                    item[9]=(item[9]&254)|(1 if mode=='record-known' else 0)
                    if mode=='shared-known':
                        offset={1:0x3d6c,2:0x3d7c,3:0x4100,4:0x3d81}.get(item[0])
                        if offset is not None:data[offset+(item[1]>>3)]|=1<<(item[1]&7)
                    state['records'][str(handle)]=item.hex()
                if mode=='fixed':raw[9]|=64
                if mode=='empty':struct.pack_into('<H',raw,36,0)
                if mode=='missing':
                    player=struct.unpack_from('<H',data,0x4dea)[0];player_raw=bytearray.fromhex(state['records'][str(player)]);struct.pack_into('<H',player_raw,0x6c,0);state['records'][str(player)]=player_raw.hex()
                state['data']=data.hex();state['records'][str(bag)]=raw.hex()
                native,managed=self.compare(dict(operation='sort-pack',state=state,input={}))
                self.assertEqual(native['sortInvalidatedWindows'],managed['sortInvalidatedWindows'])
                self.assertEqual(native['randomDraws'],[])
                if mode in ('fixed','empty','missing'):
                    self.assertEqual(bytes.fromhex(native['state']['data'])[:0x6000],bytes.fromhex(state['data'])[:0x6000])
                    for field in ('records','nextHandle','levelCaches'):self.assertEqual(native['state'].get(field),state.get(field))

    def test_sort_pack_each_native_factory_kind(self):
        covered=set()
        for kind in range(1,17):
            with self.subTest(kind=kind):
                made=step(dict(operation='item-factory',state=self.traces[5]['before'],input=dict(kind=kind,subtype=0,mode=64,depth=3,attachToBag=True,allowAttachFailure=True)))
                state=made['state'];data=bytes.fromhex(state['data']);player=struct.unpack_from('<H',data,0x4dea)[0]
                bag=struct.unpack_from('<H',bytes.fromhex(state['records'][str(player)]),0x6c)[0];raw=bytes.fromhex(state['records'][str(bag)])
                for index in range(struct.unpack_from('<H',raw,36)[0]):
                    handle=struct.unpack_from('<H',raw,43+index*5)[0];covered.add(bytes.fromhex(state['records'][str(handle)])[0])
                native,managed=self.compare(dict(operation='sort-pack',state=state,input={}))
                self.assertEqual(native['sortInvalidatedWindows'],managed['sortInvalidatedWindows'])
        # Retain the Small Pack rejection above. A separately prepared original Large Pack exercises the bulky shield branch.
        large=step(dict(operation='item-factory',state=self.traces[5]['before'],input=dict(kind=16,subtype=3,mode=64,depth=3,replacePack=True)))['state']
        shield=step(dict(operation='item-factory',state=large,input=dict(kind=8,subtype=0,mode=64,depth=3,attachToBag=True)))
        large_state=step(dict(operation='item-factory',state=shield['state'],input=dict(kind=1,subtype=7,mode=64,depth=3,attachToBag=True)))['state']
        native,managed=self.compare(dict(operation='sort-pack',state=large_state,input={}))
        covered.add(8)
        self.assertEqual(native['sortInvalidatedWindows'],managed['sortInvalidatedWindows'])
        self.assertEqual(covered,set(range(1,17)))

    def test_sort_pack_original_menu_caller_consumes_pending_time(self):
        source,bag=self.sort_pack_source()
        for action,duration in ((0,0),(0x19,0),(0x39,0),(0x39,1),(0x39,50)):
            with self.subTest(action=action,duration=duration):
                state=json.loads(json.dumps(source));data=bytearray.fromhex(state['data'])
                struct.pack_into('<H',data,0x4eae,0x1234);struct.pack_into('<H',data,0x32c,action);struct.pack_into('<H',data,0x32e,duration);state['data']=data.hex()
                native,managed=self.compare(dict(operation='sort-pack-command',state=state,input={}))
                self.assertTrue(native['oracleContract']['wholeNativeCommand'])
                self.assertEqual(struct.unpack_from('<H',bytes.fromhex(native['state']['data']),0x32c)[0],0)

    def test_sort_pack_unknown_queued_command_refuses_and_restores_sort(self):
        state,bag=self.sort_pack_source();data=bytearray.fromhex(state['data']);struct.pack_into('<H',data,0x32c,0x1b);state['data']=data.hex()
        managed=self.managed_step(dict(operation='sort-pack-command',state=state,input={}))
        self.assertIsNotNone(managed['unsupported']);self.assertIn('Queued action',managed['unsupported'])
        self.assertEqual(bytes.fromhex(managed['state']['data'])[:0x6000],data[:0x6000])
        self.assertEqual(managed['state']['records'],state['records']);self.assertEqual(managed['state']['nextHandle'],state['nextHandle'])
        self.assertEqual(managed['randomDraws'],[])

    def test_sort_pack_reserved_factory_inputs(self):
        protocol=json.loads((ROOT/'analysis/recovery/episode-1-sort-pack-protocol.json').read_text())
        self.assertEqual(protocol['heldOutFactoryRandomStates'],[9157,27183,40829,62011])
        self.assertEqual(protocol['reservedBeforeImplementation'],'0b364e4b')
        for random_state in protocol['heldOutFactoryRandomStates']:
            with self.subTest(randomState=random_state):
                state,bag=self.sort_pack_source(random_state)
                self.assertEqual([row['kind'] for row in self.sort_pack_attachments],list(range(1,17)))
                print('SORT_PACK_PREPARATION '+json.dumps(dict(randomState=random_state,attachments=self.sort_pack_attachments)))
                native,managed=self.compare(dict(operation='sort-pack',state=state,input={}))
                self.assertEqual(native['sortInvalidatedWindows'],managed['sortInvalidatedWindows'])
                self.assertEqual(native['randomDraws'],[])

    def test_mode_zero_item_names_custom_quality_and_charge_knowledge(self):
        # Development matrix, original factory sources; no capture or corpus replay.
        cases = 0
        for kind in range(1, 17):
            source = self.traces[5]['before']
            made = step(dict(operation='item-factory', state=dict(source, records=dict(source['records']),
                nextHandle=max(map(int, source['records']))+2), input=dict(kind=kind, subtype=0, mode=64, depth=3)))
            original, handle = made['state'], made['result']
            for flags in (0, 1, 3, 5, 7):
                for custom in (None, '', 'Named blade', 'Rune 9 of 2', '2nd wand'):
                    for known in ((False, True) if kind in (3, 4) and flags == 0 else (False,)):
                        with self.subTest(kind=kind, flags=flags, custom=custom, known=known):
                            state = dict(original, records=dict(original['records']))
                            data = bytearray.fromhex(state['data']); raw = bytearray.fromhex(state['records'][str(handle)])
                            raw[9] = (raw[9] & 0xf8) | flags
                            if kind in (3, 4):
                                offset = (0x4100 if kind == 3 else 0x3d81) + (raw[1] >> 3)
                                data[offset] = 1 << (raw[1] & 7) if known else 0
                                struct.pack_into('<H', raw, 14, 12)
                            if custom is not None:
                                name_handle = state['nextHandle']; state['nextHandle'] += 2
                                state['records'][str(name_handle)] = (custom.encode('latin1') + b'\0').hex()
                                struct.pack_into('<H', raw, 6, name_handle)
                            else:
                                struct.pack_into('<H', raw, 6, 0)
                            state['records'][str(handle)] = raw.hex(); state['data'] = data.hex()
                            native, managed = self.compare(dict(operation='item-name', state=state,
                                input=dict(handle=handle)))
                            self.assertEqual(native['itemName'], managed['itemName'])
                            self.assertEqual(native['randomDraws'], [])
                            self.assertEqual(native['messages'], [])
                            self.assertEqual(native['state']['data'][:0xc000], managed['state']['data'][:0xc000])
                            self.assertEqual(native['state']['records'], managed['state']['records'])
                            for key, value in state['records'].items():
                                self.assertEqual(managed['state']['records'][key], value)
                            self.assertEqual(managed['state']['data'], state['data'])
                            cases += 1
        self.assertEqual(cases, 410)

    def test_mode_zero_all_charged_tables_obey_global_knowledge(self):
        for kind, count, table in ((3, 20, 0x4100), (4, 17, 0x3d81)):
            for subtype in range(count):
                source = self.traces[5]['before']
                made = step(dict(operation='item-factory', state=dict(source, records=dict(source['records']),
                    nextHandle=max(map(int, source['records']))+2), input=dict(kind=kind, subtype=subtype, mode=64, depth=3)))
                original, handle = made['state'], made['result']
                for known, charges in ((False, 0), (False, 3), (True, 0), (True, 3)):
                    with self.subTest(kind=kind, subtype=subtype, known=known, charges=charges):
                        state = dict(original, records=dict(original['records'])); data = bytearray.fromhex(state['data'])
                        raw = bytearray.fromhex(state['records'][str(handle)]); raw[9] &= ~1
                        self.assertEqual(raw[:2], bytes((kind, subtype)))
                        struct.pack_into('<H', raw, 6, 0); struct.pack_into('<H', raw, 14, charges << 2)
                        data[table + (subtype >> 3)] = 1 << (subtype & 7) if known else 0
                        state['records'][str(handle)] = raw.hex(); state['data'] = data.hex()
                        native, managed = self.compare(dict(operation='item-name', state=state, input=dict(handle=handle)))
                        self.assertEqual(native['itemName'], managed['itemName'])
                        self.assertEqual(native['randomDraws'], [])
                        self.assertEqual(native['messages'], [])
                        self.assertEqual(native['state']['records'], state['records'])
                        self.assertEqual(managed['state']['records'], state['records'])
                        self.assertEqual(managed['state']['data'], state['data'])

    def ordered_gain_level_state(self,kind,subtype,effects,enable_use=False):
        state,handle=self.inventory_transfer_state(kind,subtype)
        state=step(dict(operation='inventory-transfer',state=state,input=dict(handle=handle,destination='hand')))['state']
        state=dict(state,records=dict(state['records']));data=bytearray.fromhex(state['data'])
        struct.pack_into('<HII',data,0x4d04,1,0,0)
        raw=bytearray.fromhex(state['records'][str(handle)])[:12]+bytearray(10*len(effects))
        raw[10]=(len(effects)<<4)|len(effects)
        if enable_use:raw[8]|=4
        struct.pack_into('<I',raw,2,0x89abcdef)
        for i,(effect,param,arg0,arg1) in enumerate(effects):
            struct.pack_into('<5H',raw,12+i*10,0x1000|effect,0,param,arg0,arg1)
        state.update(data=data.hex());state['records'][str(handle)]=raw.hex()
        return state,handle

    def test_ordered_gain_level_103_whole_command_properties_and_spell_choice(self):
        cases=((1,42,[(103,65535,0x1234,0xabcd)]),(1,2,[(103,0,65535,65535),(3,1,17,19)]),
               (2,0,[(3,1,1,2),(103,7,3,4)]),(1,27,[(103,1,1,0),(103,2,5,6),(3,1,7,8)]),
               (1,42,[(103,65535,17,19),(5,0,0,0)]),(5,0,[(103,42,13,17)]))
        for kind,subtype,effects in cases:
            state,handle=self.ordered_gain_level_state(kind,subtype,effects,enable_use=kind in (2,5))
            count=sum(row[0]==103 for row in effects)
            for choices in ([[],[0],[0,1]] if count==2 else [[],[0]]):
                with self.subTest(kind=kind,subtype=subtype,choices=choices):
                    request=dict(operation='item-use-command',state=state,input=dict(selectionIndex=7,spellChoices=choices))
                    native=step(request);after=bytes.fromhex(native['state']['data'])
                    pending=len(choices)<count
                    self.assertEqual(native['oracleContract']['initialCommandCompleted'],not pending)
                    self.assertEqual(struct.unpack_from('<H',after,0x4d04)[0],1+len(choices)+int(pending))
                    if pending:
                        self.assertEqual(native['pendingSpellChoice']['level'],2+len(choices))
                        self.assertEqual(struct.unpack_from('<H',after,0x4c28)[0],handle)
                        self.assertIn(str(handle),native['state']['records'])
                    else:
                        self.assertIsNone(native['pendingSpellChoice'])
                        self.assertEqual(struct.unpack_from('<H',after,0x4c28)[0],0)
                        if bytes.fromhex(state['records'][str(handle)])[8]&0x10:
                            self.assertNotIn(str(handle),native['state']['records'])
                        else:self.assertIn(str(handle),native['state']['records'])
                    _,managed=self.compare(request)
                    self.assertEqual(native['pendingSpellChoice'],managed['pendingSpellChoice'])

    def test_ordered_gain_level_scroll_without_native_use_flag_is_not_dispatched(self):
        # Preserve the first discovered kind2/sub0 factory input unchanged:
        # original1522's byte8 bit4 guard emits13c before reading descriptors.
        state,handle=self.ordered_gain_level_state(2,0,[(3,1,1,2),(103,7,3,4)])
        self.assertEqual(bytes.fromhex(state['records'][str(handle)])[8]&4,0)
        native,_=self.compare(dict(operation='item-use-command',state=state,input=dict(selectionIndex=7)))
        self.assertIsNone(native['pendingSpellChoice'])
        self.assertEqual(native['nativeEffectDispatches'],[])
        self.assertNotIn(str(handle),native['state']['records'])  # Original consumable tail still runs.

    def test_ordered_gain_level_defers_existing_target_until_spell_choice(self):
        state,handle=self.ordered_gain_level_state(1,42,[(105,2,0,0),(103,7,3,4)])
        for choices in ([],[0]):
            with self.subTest(choices=choices):
                request=dict(operation='item-use-command',state=state,input=dict(selectionIndex=7,spellChoices=choices,cancel=True))
                native,managed=self.compare(request)
                self.assertEqual(native['pendingSpellChoice'],managed['pendingSpellChoice'])
                self.assertEqual(native['oracleContract']['initialCommandCompleted'],bool(choices))
                self.assertEqual(str(handle) in native['state']['records'],not choices)

    def test_ordered_gain_level_late_unknown_after_choice_restores_command_start(self):
        cases=([(103,65535,17,19),(105,25,0,0)],[0]), ([(103,1,0,0),(103,2,0,0),(105,25,0,0)],[0,1]), ([(103,1,0,0),(0x91,12,1,0),(103,2,0,0)],[0]), ([(0x91,12,1,0),(103,2,0,0)],[])
        for effects,choices in cases:
            with self.subTest(effects=effects,choices=choices):
                state,handle=self.ordered_gain_level_state(1,42,effects)
                request=dict(operation='item-use-command',state=state,input=dict(selectionIndex=7,spellChoices=choices))
                refused=self.managed_step(request)
                self.assertIsNotNone(refused['unsupported'])
                for key in ('data','records','nextHandle'):
                    self.assertEqual(refused['state'].get(key),state.get(key),key)
                self.assertEqual(normalize_level_caches(refused['state'].get('levelCaches') or dict(memory={},disk={})),normalize_level_caches(state.get('levelCaches') or dict(memory={},disk={})))
                self.assertEqual(refused['randomDraws'],[])
                self.assertIsNone(refused.get('pendingSpellChoice'))
                self.assertIsNone(refused.get('storyPage'))
                self.assertEqual(refused['messages'],[])

    def terminal_cleanup_state(self,area=7):
        # Actual native new-character initializer/fixed builder, not the old
        # scheduler component whose uninitialized shop owner word7 is invalid.
        return step(dict(operation='construct-fixed-state',input=dict(attributes=[72,20,72,66],difficulty=0,
            seed=12345,area=area,entry=0,localDateTime='1993-08-07T14:22:09Z')))['state']

    def test_terminal_cleanup_native_owned_graph_and_registered_orphan(self):
        for area,orphan in ((7,False),(9,False),(9,True)):
            with self.subTest(area=area,orphan=orphan):
                state=self.terminal_cleanup_state(area);state=dict(state,records=dict(state['records']))
                retained=None
                if orphan:
                    data=bytearray.fromhex(state['data']);roster=struct.unpack_from('<H',data,0x4eba)[0]
                    raw=bytearray.fromhex(state['records'][str(roster)]);count=struct.unpack_from('<H',raw)[0]
                    self.assertGreater(count,0);actor=struct.unpack_from('<H',raw,4)[0]
                    clone=bytearray.fromhex(state['records'][str(actor)]);retained=state['nextHandle'];state['nextHandle']+=2
                    clone[22:24]=bytes((255,255));struct.pack_into('<H',clone,28,retained)
                    state['records'][str(retained)]=clone.hex()
                    grown=bytearray(4+(count+1)*2);struct.pack_into('<HH',grown,0,count+1,count+1)
                    grown[4:4+count*2]=raw[4:4+count*2];struct.pack_into('<H',grown,4+count*2,retained)
                    state['records'][str(roster)]=grown.hex()
                native,managed=self.compare(dict(operation='terminal-cleanup',state=state,input={}))
                self.assertFalse(native['oracleContract']['wholeNativeCommand'])
                self.assertEqual(native['terminalCleanup']['freeOrder'],managed['terminalCleanup']['freeOrder'])
                self.assertEqual(native['terminalCleanup']['retainedHandles'],managed['terminalCleanup']['retainedHandles'])
                freed=native['terminalCleanup']['freeOrder'];self.assertEqual(len(freed),len(set(freed)))
                self.assertEqual(set(map(int,state['records']))-set(freed),set(map(int,native['state']['records'])))
                if retained is not None:
                    self.assertEqual(native['state']['records'],{str(retained):state['records'][str(retained)]})
                else:self.assertEqual(native['state']['records'],{})
                self.assertEqual(native['randomDraws'],[]);self.assertEqual(native['messages'],[])
                self.assertEqual(native['state']['nextHandle'],state['nextHandle'])
                repeated,_=self.compare(dict(operation='terminal-cleanup',state=native['state'],input={}))
                self.assertEqual(repeated['state']['records'],native['state']['records'])
                self.assertEqual(repeated['terminalCleanup']['freeOrder'],[])

    def test_terminal_cleanup_native_current_pending_and_memory_disk_cache(self):
        for storage in ('none','memory','disk'):
            with self.subTest(storage=storage):
                state=self.terminal_cleanup_state();data=bytearray.fromhex(state['data'])
                data[0x4eb6]=1  # Declared post-new-character phase;0494 caches only active phase1.
                if storage=='disk':struct.pack_into('<H',data,0x4c6e,1)
                state=dict(state,data=data.hex())
                if storage!='none':
                    state=step(dict(operation='level-enter',state=state,input=dict(level=8,entry=0)))['state']
                    self.assertTrue(state['levelCaches'][storage])
                for queue in ('world','player'):
                    state=step(dict(operation='queue-effect-insert',state=state,
                        input=dict(queue=queue,duration=100,type=0,parameter=0,arg0=0,arg1=0)))['state']
                    state=step(dict(operation='queue-effect-insert',state=state,
                        input=dict(queue=queue,duration=200,type=0,parameter=0,arg0=0,arg1=0)))['state']
                native,managed=self.compare(dict(operation='terminal-cleanup',state=state,input={}))
                self.assertEqual(native['terminalCleanup']['freeOrder'],managed['terminalCleanup']['freeOrder'])
                after=bytes.fromhex(native['state']['data'])
                for offset in (0x4dea,0x4ce6,0x4e1e,0x4154,0x4de0,0x504,0x506,0x508):
                    self.assertEqual(struct.unpack_from('<H',after,offset)[0],0)
                self.assertEqual(native['state']['levelCaches']['memory'],{})
                self.assertEqual(native['state']['levelCaches']['disk'],{})
                if storage=='disk':self.assertTrue(any(row['operation']=='delete' for row in native['nativeCacheFileOperations']))

    def test_terminal_cleanup_native_parent_and_children_destroy_actual_callbacks(self):
        baseline={}
        for reversed_children,layout in ((False,0),(True,0),(False,1),(True,1)):
            for active in (0,1,65535):
                with self.subTest(reversedChildren=reversed_children,active=active,layout=layout):
                    state=self.terminal_cleanup_state();data=bytearray.fromhex(state['data'])
                    player=struct.unpack_from('<H',data,0x4dea)[0];raw=bytes.fromhex(state['records'][str(player)])
                    owners=[struct.unpack_from('<H',raw,offset)[0] for offset in (108,113)]
                    struct.pack_into('<H',data,0x4d88,0x7000);struct.pack_into('<H',data,0x4cbc,2)
                    struct.pack_into('<H',data,0x4914,active);data[0x1ca]=layout
                    windows=[]
                    pairs=list(zip((0x7100,0x7101),owners))
                    for index,(handle,owner) in enumerate(pairs):
                        offset=0x4b60+index*17
                        struct.pack_into('<H',data,offset,handle);data[offset+10]=2
                        struct.pack_into('<HH',data,offset+13,0,owner)
                        windows.append(dict(handle=handle,clientRect=[0,0,160,400],windowRect=[0,0,160,400],clientOrigin=[0,0]))
                    context=dict(parent=dict(handle=0x7000,clientRect=[0,0,320,400],windowRect=[0,0,320,400],clientOrigin=[0,0]),
                        windows=list(reversed(windows)) if reversed_children else windows)
                    width,height=(struct.unpack_from('<H',data,offset)[0]*32 for offset in (0x495e,0x4d68))
                    paint=dict(clientRect=[0,0,width,height],dirtyRects=[])
                    native,managed=self.compare(dict(operation='terminal-cleanup',state=dict(state,data=data.hex()),input={},
                        inventoryWindowContext=context,paintContext=paint))
                    after=bytes.fromhex(native['state']['data'])
                    self.assertEqual(native['terminalCleanup']['freeOrder'],managed['terminalCleanup']['freeOrder'])
                    self.assertEqual(native['terminalCleanup']['destroyedWindows'],managed['terminalCleanup']['destroyedWindows'])
                    self.assertEqual([struct.unpack_from('<H',after,o)[0] for o in (0x4d88,0x4cbc,0x4914)],[0,0,65535])
                    self.assertEqual(after[0x4b60:0x4be8],bytes(136))
                    callbacks=native['inventoryWindowState']['callbacks'][0]['callbacks']
                    self.assertEqual(callbacks,[(0x7000,2)]+[(window['handle'],2) for window in context['windows']])
                    self.assertEqual(native['paintContract']['afterHost']['dirtyRects'],[paint['clientRect']])
                    self.assertEqual(native['nativePaintEvents'],[])
                    logical=dict(native['state'],data=native['state']['data'][:0xc000])  # Existing <6000 DS + logical heap boundary.
                    if layout not in baseline:baseline[layout]=logical
                    else:self.assertEqual(logical,baseline[layout])

    def test_terminal_cleanup_native_retail_stock_after_actual_entry_and_close(self):
        for event in (6,16):
            with self.subTest(event=event):
                state=self.terminal_cleanup_state();data=bytearray.fromhex(state['data'])
                index=next(i for i in range(1,256) if (h:=struct.unpack_from('<H',data,0x4960+i*2)[0]) and bytes.fromhex(state['records'][str(h)])[5]>>2==event)
                y,x=next((y,x) for y in range(64) for x in range(1,64) if data[0xce4+(y*64+x)*3]==index)
                data[0x4d1c:0x4d20]=bytes((y,x-1,y,x-1));data[0x4eb6]=1
                struct.pack_into('<H',data,0x4d88,0x7000);struct.pack_into('<H',data,0x5ae,65535)
                cell=0xce2+(y*64+x-1)*3;data[cell:cell+3]=bytes((1,0,0))
                entered=step(dict(operation='queued-movement',state=dict(state,data=data.hex()),input=dict(action=3)))['state']
                after=bytes.fromhex(entered['data']);self.assertEqual(after[0x4eb6],2)
                if event==16:self.assertNotEqual(struct.unpack_from('<H',after,0x52e+5*14)[0],0)
                closed=step(dict(operation='merchant-close',state=entered,input={}))['state']
                context=dict(parent=dict(handle=0x7000,clientRect=[0,0,320,400],windowRect=[0,0,320,400],clientOrigin=[0,0]),windows=[])
                native,managed=self.compare(dict(operation='terminal-cleanup',state=closed,input={},inventoryWindowContext=context))
                self.assertEqual(native['state']['records'],{})
                self.assertEqual(native['terminalCleanup']['freeOrder'],managed['terminalCleanup']['freeOrder'])
                self.assertEqual(native['terminalCleanup']['destroyedWindows'],[0x7000])

    def test_terminal_cleanup_unknown_parent_refuses_before_owned_frees(self):
        state=self.terminal_cleanup_state();data=bytearray.fromhex(state['data'])
        struct.pack_into('<H',data,0x4d88,0x7000)
        state=dict(state,data=data.hex())
        managed=self.managed_step(dict(operation='terminal-cleanup',state=state,input={}))
        self.assertIn('Native1018:0000',managed['unsupported'])
        for field in ('data','records','nextHandle'):
            self.assertEqual(managed['state'][field],state[field],field)
        self.assertEqual(managed['terminalCleanup']['freeOrder'],[])
        self.assertEqual(managed['terminalCleanup']['destroyedWindows'],[])
        self.assertEqual(managed['randomDraws'],[])

    def test_terminal_cleanup_native_custom_icon_flag_and_opaque_handle(self):
        baseline=None
        for flag in (0,1):
            for icon in (0,0x7779):
                with self.subTest(flag=flag,icon=icon):
                    state=self.terminal_cleanup_state();data=bytearray.fromhex(state['data'])
                    data[0x4d23]=flag;struct.pack_into('<H',data,0x4d24,icon)
                    native,managed=self.compare(dict(operation='terminal-cleanup',state=dict(state,data=data.hex()),input={}))
                    after=bytes.fromhex(native['state']['data'])
                    self.assertEqual(struct.unpack_from('<H',after,0x4d24)[0],0 if flag else icon)
                    self.assertEqual(after[0x4d23],flag)
                    self.assertEqual(native['terminalCleanup']['destroyedIcons'],[dict(handle=icon,result=int(icon!=0))] if flag else [])
                    self.assertEqual(native['terminalCleanup']['freeOrder'],managed['terminalCleanup']['freeOrder'])
                    if baseline is None:baseline=native['terminalCleanup']['freeOrder']
                    else:self.assertEqual(native['terminalCleanup']['freeOrder'],baseline)
                    self.assertEqual(native['state']['records'],{})  # Opaque icon is not an item/local handle.

    def test_terminal_phase_original_continuation_and_host_calls(self):
        source=self.terminal_cleanup_state()
        for previous in (1,2,4,5,6):
            for phase in (5,6,7):
                for flags in (0,255):
                    with self.subTest(previous=previous,phase=phase,flags=flags):
                        data=bytearray.fromhex(source['data']);data[0x4eb6]=previous;data[0x4eb7]=flags
                        # Explicit logical process bindings; no actor/map/seed edits.
                        struct.pack_into('<H',data,0x4cc0,0x1233);struct.pack_into('<H',data,0x4ea8,0x1235)
                        state=dict(source,data=data.hex())
                        state,paint=self.declared_command_paint_host(state);paint['dirtyRects']=[]
                        native,managed=self.compare(dict(operation='terminal-phase',state=state,input=dict(phase=phase),paintContext=paint))
                        self.assertEqual(native['result'],0)
                        self.assertEqual(native['terminalCleanup']['freeOrder'],managed['terminalCleanup']['freeOrder'])
                        self.assertEqual(native['terminalPhase']['hostCalls'],managed['terminalPhase']['hostCalls'])
                        after=bytes.fromhex(native['state']['data'])
                        self.assertEqual(after[0x4eb6:0x4eb8],bytes((phase,flags&0xe6)))
                        calls=native['terminalPhase']['hostCalls'];self.assertTrue(calls)
                        self.assertTrue(all(call['phase']==phase for call in calls))
                        self.assertEqual(calls[0]['api'],'SetScrollRange')
                        menus=[call for call in calls if call['api']=='EnableMenuItemForWindow']
                        self.assertEqual([call['args'][1:] for call in menus],[[0x68,1],[0xbc,1],[0xae,1],[4,0x401],[0x76,1],[6,0x401],[7,0x401]] if phase in (5,6) else [])
                        self.assertEqual(exact_rectangle_union(native['paintContract']['afterHost']['dirtyRects']),exact_rectangle_union([paint['clientRect']]))

    def test_terminal_phase_owned_window_and_optional_status_invalidation(self):
        source=self.terminal_cleanup_state();data=bytearray.fromhex(source['data'])
        player=struct.unpack_from('<H',data,0x4dea)[0];bag=struct.unpack_from('<H',bytes.fromhex(source['records'][str(player)]),108)[0]
        struct.pack_into('<H',data,0x4d88,0x7000);struct.pack_into('<H',data,0x4cbc,1);struct.pack_into('<H',data,0x4914,0)
        struct.pack_into('<H',data,0x4b60,0x7100);data[0x4b6a]=2;struct.pack_into('<HH',data,0x4b6d,0,bag)
        struct.pack_into('<H',data,0x4bea,0x1236);data[0x4eb6]=2;data[0x4eb7]=0xa9
        context=dict(parent=dict(handle=0x7000,clientRect=[0,0,320,400],windowRect=[0,0,320,400],clientOrigin=[0,0]),
            windows=[dict(handle=0x7100,clientRect=[0,0,160,400],windowRect=[0,0,160,400],clientOrigin=[0,0])])
        native,managed=self.compare(dict(operation='terminal-phase',state=dict(source,data=data.hex()),input=dict(phase=6),inventoryWindowContext=context))
        self.assertEqual(native['terminalPhase']['hostCalls'],managed['terminalPhase']['hostCalls'])
        self.assertEqual(native['terminalPhase']['hostCalls'][-1],dict(api='InvalidateRect',args=[0x1236,0],phase=6))
        self.assertEqual(native['terminalCleanup']['destroyedWindows'],[0x7100,0x7000])
        self.assertEqual(native['terminalCleanup']['freeOrder'],managed['terminalCleanup']['freeOrder'])

    def test_terminal_phase_unknown_parent_refuses_atomically_and_validates_phase(self):
        source=self.terminal_cleanup_state();data=bytearray.fromhex(source['data'])
        struct.pack_into('<H',data,0x4d88,0x7000);data[0x4eb6]=2
        state=dict(source,data=data.hex());request=dict(operation='terminal-phase',state=state,input=dict(phase=5))
        with self.assertRaisesRegex(NotImplementedError,'inventoryWindowContext'):step(request)
        refused=self.managed_step(request);self.assertIsNotNone(refused['unsupported'])
        self.assertEqual(refused['state']['data'],state['data']);self.assertEqual(refused['state']['records'],state['records'])
        self.assertEqual(refused['randomDraws'],[]);self.assertEqual(refused['terminalPhase']['hostCalls'],[])
        for phase in (0,4,8,65535,True):
            with self.subTest(invalid=phase):
                request=dict(operation='terminal-phase',state=source,input=dict(phase=phase))
                with self.assertRaises(ValueError):step(request)
                self.managed.stdin.write(json.dumps(request)+'\n');self.managed.stdin.flush()
                rejected=json.loads(self.managed.stdout.readline());self.assertIn('error',rejected)

    def terminal_complete_state(self,winner=False,reason='a dev foe',source=None):
        state=self.terminal_cleanup_state() if source is None else source
        data=bytearray.fromhex(state['data']);data[0x4eb6]=4;data[0x4eb7]=0xa8|int(winner)
        struct.pack_into('<H',data,0x4cc0,0x1233);struct.pack_into('<H',data,0x4ea8,0x1235)
        struct.pack_into('<I',data,0x3cfa,600);struct.pack_into('<I',data,0x4d06,100)
        struct.pack_into('<I',data,0x4c5c,0xdeadbeef)
        encoded=reason.encode('ascii');data[0x4d8e:0x4dde]=encoded+bytes(80-len(encoded))
        return dict(state,data=data.hex(),records=dict(state['records']))

    def high_score_window_context(self):
        return dict(handle=0x7200,doneHandle=0x7201,resetHandle=0x7202,
            originalButtonProcedure=0xf1234567,procedureInstance=0xf0007500)

    def compare_terminal_complete(self,state,inputs,**extra):
        request=dict(operation='terminal-complete',state=state,input=inputs,**extra)
        if inputs['highScoreCreateSuccess']:request['highScoreWindowContext']=self.high_score_window_context()
        native,managed=self.compare(request)
        for field in ('scoreWindow','terminalPhase','scoreWindowPaints'):
            self.assertEqual(native[field],managed[field])
        for field in ('file','table'):self.assertEqual(native['scoreUpdate'][field],managed['scoreUpdate'][field])
        self.assertEqual(native['terminalCleanup']['freeOrder'],managed['terminalCleanup']['freeOrder'])
        self.assertEqual(native['terminalCleanup']['retainedHandles'],managed['terminalCleanup']['retainedHandles'])
        self.assertEqual(native['terminalCleanup']['destroyedWindows'],managed['terminalCleanup']['destroyedWindows'])
        after=bytes.fromhex(native['state']['data']);before=bytes.fromhex(state['data'])
        self.assertEqual(after[0x4eb6],6 if before[0x4eb7]&1 else 5)
        self.assertEqual(after[0x4eb7],before[0x4eb7]&0xe6)
        self.assertEqual(struct.unpack_from('<H',after,0x4dea)[0],0)
        self.assertEqual(native['randomDraws'],[]);self.assertEqual(native['result'],0)
        return native,managed

    def test_terminal_complete_original_finalizer_and_high_score_create_callbacks(self):
        table=bytearray(1760)
        for i in range(10):
            struct.pack_into('<III',table,i*176+80,0x7fffffff,0xffffffff,0);table[i*176+92]=7
        rejected=bytes(value^0x55 for value in table).hex();empty=(bytes([0x55])*1760).hex()
        cases=(('death-fail',False,'foe',None,True,True,False),('winner-fail',True,'foe',None,True,True,False),
            ('death-open',False,'foe',None,True,True,True),('winner-open',True,'foe',None,True,True,True),
            ('empty-death',False,'',None,True,True,True),('empty-winner',True,'',None,True,True,True),
            ('reject-death',False,'foe',rejected,True,True,True),('reject-winner',True,'foe',rejected,True,True,True),
            ('write-fail-missing',False,'foe',None,True,False,True),('write-fail-existing',True,'foe',empty,True,False,False),
            ('read-and-write-fail',False,'foe',rejected,False,False,False),('read-fail-replace',True,'foe',rejected,False,True,True))
        for label,winner,reason,payload,read_success,write_success,create_success in cases:
            with self.subTest(case=label):
                state=self.terminal_complete_state(winner,reason)
                native,_=self.compare_terminal_complete(state,dict(scoreFile=payload,readOpenSuccess=read_success,
                    writeOpenSuccess=write_success,highScoreCreateSuccess=create_success))
                qualifies=bool(reason) and not(label.startswith('reject-'))
                window=native['scoreWindow'];self.assertEqual(window['attempted'],qualifies)
                calls=native['nativeScoreWindowCalls']
                parents=[call for call in calls if call['api']=='CreateWindow' and call['className']=='HighScore']
                self.assertEqual([call['parent'] for call in parents],[struct.unpack_from('<H',bytes.fromhex(state['data']),0x4eae)[0]] if qualifies else [])
                self.assertEqual(window['open'],qualifies and create_success)
                self.assertEqual(window['ownerEnabled'],not window['open'])
                after=bytes.fromhex(native['state']['data'])
                self.assertEqual(struct.unpack_from('<I',after,0x4c5c)[0],self.high_score_window_context()['originalButtonProcedure'] if window['open'] else 0xdeadbeef)
                self.assertEqual(native['nativeScoreCallbacks'],[dict(handle=0x7200,message=1,nativeEntry='1008:2a74')] if window['open'] else [])
                if window['open']:
                    self.assertEqual([button['text'] for button in window['buttons']],['Done','Reset'])
                    self.assertEqual([button['procedure'] for button in window['buttons']],[self.high_score_window_context()['procedureInstance']]*2)
                if not reason or label.startswith('reject-'):self.assertEqual(native['scoreUpdate']['file'],payload)
                if not write_success and reason and qualifies:self.assertTrue(native['messages'])

    def test_terminal_complete_live_wealth_and_owned_inventory_cache(self):
        for bank in (0,0xfffffff0):
            with self.subTest(bank=bank):
                state=self.terminal_complete_state();data=bytearray.fromhex(state['data']);records=dict(state['records'])
                player=struct.unpack_from('<H',data,0x4dea)[0];inventory=bytearray.fromhex(records[str(player)])
                purse=struct.unpack_from('<H',inventory,113)[0];wallet=bytearray.fromhex(records[str(purse)]);delta=0
                for index,quantity in enumerate((240,13,29,7)):
                    handle=struct.unpack_from('<H',wallet,43+index*5)[0];coin=bytearray.fromhex(records[str(handle)])
                    delta+=quantity-struct.unpack_from('<I',coin,18)[0];struct.pack_into('<I',coin,18,quantity);records[str(handle)]=coin.hex()
                for raw in (inventory,wallet):
                    for offset in (12,16):struct.pack_into('<I',raw,offset,(struct.unpack_from('<I',raw,offset)[0]+delta)&0xffffffff)
                records[str(player)]=inventory.hex();records[str(purse)]=wallet.hex();struct.pack_into('<I',data,0x4c62,bank)
                state=dict(state,data=data.hex(),records=records)
                native,_=self.compare_terminal_complete(state,dict(scoreFile=None,highScoreCreateSuccess=False))
                self.assertEqual(struct.unpack_from('<I',bytes.fromhex(native['state']['data']),0x834)[0],(bank+10270)&0xffffffff)
        source=self.terminal_cleanup_state();data=bytearray.fromhex(source['data']);data[0x4eb6]=1
        source=step(dict(operation='level-enter',state=dict(source,data=data.hex()),input=dict(level=8,entry=0)))['state']
        self.assertTrue(source['levelCaches']['memory'])
        state=self.terminal_complete_state(True,source=source);data=bytearray.fromhex(state['data'])
        player=struct.unpack_from('<H',data,0x4dea)[0];bag=struct.unpack_from('<H',bytes.fromhex(state['records'][str(player)]),108)[0]
        struct.pack_into('<H',data,0x4d88,0x7000);struct.pack_into('<H',data,0x4cbc,1);struct.pack_into('<H',data,0x4914,0)
        struct.pack_into('<H',data,0x4b60,0x7100);data[0x4b6a]=2;struct.pack_into('<HH',data,0x4b6d,0,bag)
        context=dict(parent=dict(handle=0x7000,clientRect=[0,0,320,400],windowRect=[0,0,320,400],clientOrigin=[0,0]),
            windows=[dict(handle=0x7100,clientRect=[0,0,160,400],windowRect=[0,0,160,400],clientOrigin=[0,0])])
        native,_=self.compare_terminal_complete(dict(state,data=data.hex()),dict(scoreFile=None,highScoreCreateSuccess=True),inventoryWindowContext=context)
        self.assertEqual(native['terminalCleanup']['destroyedWindows'],[0x7100,0x7000]);self.assertTrue(native['scoreWindow']['open'])
        self.assertEqual(native['state']['levelCaches']['memory'],{})

    def test_terminal_complete_declared_positive_host_protocol_rejects_invalid_bindings(self):
        state=self.terminal_complete_state();valid=self.high_score_window_context()
        for changes in (dict(handle=0),dict(doneHandle=0),dict(resetHandle=valid['doneHandle']),dict(originalButtonProcedure=0),dict(procedureInstance=0),dict(unexpected=1)):
            with self.subTest(changes=changes):
                request=dict(operation='terminal-complete',state=state,input=dict(scoreFile=None,highScoreCreateSuccess=True),highScoreWindowContext=dict(valid,**changes))
                with self.assertRaises(ValueError):step(request)
                self.managed.stdin.write(json.dumps(request)+'\n');self.managed.stdin.flush();rejected=json.loads(self.managed.stdout.readline())
                self.assertIn('error',rejected)

    def score_paint_state(self,winner=False):
        state=self.terminal_complete_state(winner);data=bytearray.fromhex(state['data'])
        # Explicit successful abstract Win16 desktop/GDI host, not game tuning.
        for offset,value in ((0x4124,640),(0x4126,480),(0x4130,4),(0x4132,8),(0x4134,16),(0x413c,0x7777),(0x413e,0x7778)):
            struct.pack_into('<H',data,offset,value)
        return dict(state,data=data.hex())

    def score_paint_context(self,success=True):
        return dict(clientRect=[0,0,476,422],dirtyRects=[[0,0,476,422]],paintDC=0x7776 if success else 0,beginPaintSuccess=success)

    def terminal_window_request(self,phase=4,winner=False,success=True,name='',clock='2000-02-29T23:59:59Z'):
        state=self.score_paint_state(winner);data=bytearray.fromhex(state['data'])
        data[0x4eb6]=phase;struct.pack_into('<H',data,0x4eae,0x1234)
        encoded=name.encode('latin1');data[0x40ae:0x40fe]=encoded+bytes(80-len(encoded))
        return dict(operation='terminal-window',state=dict(state,data=data.hex()),
            input=dict(scoreFile=None,highScoreCreateSuccess=False),mainPaintContext=dict(
                clientRect=[0,0,640,480],dirtyRects=[[1,2,31,40]],beginPaintSuccess=success,
                paintDC=0x7776 if success else 0,localDateTime=clock))

    def test_terminal_window_actual_wm_paint_phase_dispatch_name_date_and_failed_begin(self):
        # Actual1000:0b72 WM_PAINT, not raw18b8/1b94 or a skipped failed painter.
        for phase in (4,5,6):
            for winner in (False,True):
                for success in (False,True):
                    with self.subTest(phase=phase,winner=winner,success=success):
                        request=self.terminal_window_request(phase,winner,success);native=step(request)
                        before=bytes.fromhex(request['state']['data']);after=bytes.fromhex(native['state']['data'])
                        death=phase==5 or phase==4 and not winner;event=native['terminalWindowPaints'][0]
                        self.assertEqual(event['nativeEntry'],'1008:18b8' if death else '1008:1b94')
                        self.assertEqual(event['beginSucceeded'],success);self.assertEqual(event['endWindow'],0x1234 if success else None)
                        self.assertEqual(event['lines'],(['John Doe','Died','2-29-2000','a dev foe'] if death else ['', 'Victorious this day, 2-29-2000']) if success else [])
                        self.assertEqual(after[0x40ae:0x40fe].split(b'\0',1)[0],b'John Doe' if death and success else b'')
                        self.assertEqual(native['randomDraws'],[])
                        if phase==4:
                            self.assertEqual(after[0x4eb6],6 if winner else 5);self.assertTrue(native['terminalCleanup']['freeOrder'])
                            self.assertTrue(native['scoreUpdate']['operations'])
                        else:
                            self.assertEqual(native['state']['records'],request['state']['records'])
                            self.assertEqual(native['terminalCleanup']['freeOrder'],[]);self.assertEqual(native['terminalPhase']['hostCalls'],[])
                            self.assertEqual(native['scoreUpdate']['operations'],[]);self.assertEqual(after[0x4eb6],phase)
                        if success:
                            formatter=native['nativeTerminalFormatters'][0];current,count,base,flags=struct.unpack('<4H',bytes.fromhex(formatter['scratch']))
                            length=len(formatter['text'].encode('latin1'))
                            self.assertEqual(base,formatter['destination']);self.assertEqual(current,base+length+1)
                            self.assertEqual(count,0x7ffe-length);self.assertEqual(flags,0x42)
                        else:
                            self.assertEqual(native['nativeTerminalFormatters'],[]);self.assertEqual(after[0xccc:0xcd4],before[0xccc:0xcd4])

    def test_terminal_window_whole_paint_and_finalizer_match_managed_with_scoped_stream_roles(self):
        for phase in (4,5,6):
            for winner in (False,True):
                for success in (False,True):
                    with self.subTest(phase=phase,winner=winner,success=success):
                        request=self.terminal_window_request(phase,winner,success)
                        data=bytearray.fromhex(request['state']['data']);data[0xcd3]=0xa5;request['state']['data']=data.hex()
                        native,managed=self.compare(request)
                        self.assertEqual(bytes.fromhex(native['state']['data'])[0xcd3],0xa5)
                        for field in ('scoreWindow','terminalPhase','scoreWindowPaints'):self.assertEqual(native[field],managed[field])
                        for field in ('file','table'):self.assertEqual(native['scoreUpdate'][field],managed['scoreUpdate'][field])
                        for field in ('freeOrder','retainedHandles','destroyedWindows'):self.assertEqual(native['terminalCleanup'][field],managed['terminalCleanup'][field])

    def test_terminal_window_actual_main_paint_score_paint_and_posted_close_match(self):
        for winner in (False,True):
            with self.subTest(winner=winner):
                request=self.terminal_window_request(winner=winner,clock='1993-08-07T14:22:09Z')
                request['input'].update(highScoreCreateSuccess=True,highScoreActions=['paint','done','dispatch-posted'])
                request['highScoreWindowContext']=self.high_score_window_context();request['highScorePaintContext']=self.score_paint_context()
                native,managed=self.compare(request)
                for field in ('scoreWindow','terminalPhase','scoreWindowPaints'):self.assertEqual(native[field],managed[field])
                self.assertFalse(native['scoreWindow']['open']);self.assertTrue(native['scoreWindow']['ownerEnabled'])
                self.assertTrue(native['scoreWindowPaints'][0]['lines'])
                for field in ('file','table'):self.assertEqual(native['scoreUpdate'][field],managed['scoreUpdate'][field])
                self.assertEqual(native['terminalCleanup']['freeOrder'],managed['terminalCleanup']['freeOrder'])

    def test_terminal_window_native_named_player_and_empty_reason_controls(self):
        for phase,winner,name,clock in ((4,False,'Named hero','1993-08-07T14:22:09Z'),(4,True,'Victor','1999-12-31T23:59:59Z'),(5,False,'Repaint','2001-01-01T00:00:00Z')):
            with self.subTest(phase=phase,winner=winner):
                request=self.terminal_window_request(phase,winner,True,name,clock)
                data=bytearray.fromhex(request['state']['data']);data[0x4d8e:0x4dde]=bytes(80);request['state']['data']=data.hex()
                native=step(request);self.assertEqual(native['terminalWindowPaints'][0]['lines'][0],name)
                self.assertEqual(native['scoreUpdate']['operations'],[]);self.assertFalse(native['scoreWindow']['attempted']);self.assertEqual(native['randomDraws'],[])

    def test_high_score_actual_reset_done_close_and_posted_message_dispatch(self):
        cases=([],['done'],['done','dispatch-posted'],['close'],['reset'],['reset','done','dispatch-posted'],['done','done','dispatch-posted'])
        for actions in cases:
            with self.subTest(actions=actions):
                native,_=self.compare_terminal_complete(self.terminal_complete_state(),dict(scoreFile=None,highScoreCreateSuccess=True,highScoreActions=actions))
                closed='close' in actions or 'dispatch-posted' in actions and 'done' in actions
                self.assertEqual(native['scoreWindow']['open'],not closed)
                self.assertEqual(native['scoreWindow']['ownerEnabled'],closed)
                if 'reset' in actions:
                    self.assertEqual(native['scoreUpdate']['file'],(bytes([0x55])*1760).hex())
                    self.assertEqual(native['scoreUpdate']['table'],native['scoreUpdate']['file'])
                if actions==['done']:self.assertEqual(len(native['nativeScorePostedMessages']),1)
                if closed:
                    self.assertEqual(native['nativeScorePostedMessages'],[])
                    self.assertTrue(any(call['api']=='FreeProcInstance' for call in native['nativeScoreWindowCalls']))
                    self.assertEqual(sum(cb['message']==2 for cb in native['nativeScoreCallbacks']),1)

    def test_high_score_successful_paint_rows_unsigned_clock_reset_reload_and_failed_dc(self):
        for hole in (False,True):
            for begin_success in (False,True):
                with self.subTest(hole=hole,beginSucceeded=begin_success):
                    table=bytearray(1760)
                    for index in range(10):
                        label=f'Prior {index}'.encode('ascii');reason=f'old foe {index}'.encode('ascii');offset=index*176
                        if not(hole and index==2):table[offset:offset+len(label)]=label
                        table[offset+96:offset+96+len(reason)]=reason
                        struct.pack_into('<III',table,offset+80,0xffffffff-index*37,123,(0xffffffff if index==1 else (index+1)*864000+36600))
                        table[offset+92]=(index%4)<<1
                    state=self.score_paint_state(True);data=bytearray.fromhex(state['data']);struct.pack_into('<H',data,0x4c60,3);state=dict(state,data=data.hex())
                    native,_=self.compare_terminal_complete(state,dict(scoreFile=bytes(value^0x55 for value in table).hex(),highScoreCreateSuccess=True,highScoreActions=['paint']),highScorePaintContext=self.score_paint_context(begin_success))
                    painted=native['scoreWindowPaints'][0]
                    self.assertEqual(painted['beginWindow'],0x7200);self.assertEqual(painted['beginSucceeded'],begin_success)
                    self.assertEqual(painted['endWindow'],struct.unpack_from('<H',data,0x4eae)[0] if begin_success else None)
                    self.assertEqual(len(painted['lines']),(6 if hole else 16) if begin_success else 0)
                    self.assertEqual(native['nativePaintEvents'],[])  # Never substitute the actor/scene painter.
                    after=bytes.fromhex(native['state']['data']);self.assertEqual(after[0x4140:0x4144],data[0x4140:0x4144])
                    self.assertEqual(native['scoreUpdate']['table'],bytes(value^0x55 for value in bytes.fromhex(native['scoreUpdate']['file'])).hex())
        # Both successful and failed writes are followed by an ACTUAL paint reload.
        table=bytearray(1760);table[:10]=b'Prior Hero';table[96:103]=b'old foe';self.assertEqual(len(table),1760);struct.pack_into('<III',table,80,20,1,864000)
        payload=bytes(value^0x55 for value in table).hex()
        for writable in (False,True):
            with self.subTest(writeOpenSuccess=writable):
                native,_=self.compare_terminal_complete(self.score_paint_state(True),dict(scoreFile=payload,writeOpenSuccess=writable,highScoreCreateSuccess=True,
                    highScoreActions=['paint','reset','paint','done','dispatch-posted']),highScorePaintContext=self.score_paint_context())
                first,second=native['scoreWindowPaints'];self.assertTrue(first['lines'])
                if writable:
                    self.assertEqual(second['lines'],[]);self.assertEqual(native['scoreUpdate']['file'],(bytes([0x55])*1760).hex())
                else:
                    self.assertEqual(second['lines'],first['lines']);self.assertEqual(native['scoreUpdate']['file'],payload)
                    self.assertEqual(len(native['messages']),2)  # Winner: two write failures, no death notice.
                self.assertFalse(native['scoreWindow']['open']);self.assertTrue(native['scoreWindow']['ownerEnabled'])

    def test_high_score_malformed_1759_byte_file_paint_clears_rows_after_failed_writes(self):
        # Preserve the ORIGINAL failed setup input byte-for-byte: assigning the
        # seven-byte reason to an eight-byte slice shortened the file to1759.
        table=bytearray(1760);table[:10]=b'Prior Hero';table[96:104]=b'old foe'
        struct.pack_into('<III',table,80,20,1,864000);self.assertEqual(len(table),1759)
        payload=bytes(value^0x55 for value in table).hex()
        native,_=self.compare_terminal_complete(self.score_paint_state(True),dict(scoreFile=payload,writeOpenSuccess=False,highScoreCreateSuccess=True,
            highScoreActions=['paint','reset','paint','done','dispatch-posted']),highScorePaintContext=self.score_paint_context())
        self.assertEqual(native['scoreUpdate']['file'],payload)
        self.assertEqual([paint['lines'] for paint in native['scoreWindowPaints']],[[],[]])
        self.assertEqual(native['scoreUpdate']['table'],bytes(1760).hex())
        self.assertFalse(native['scoreWindow']['open']);self.assertTrue(native['scoreWindow']['ownerEnabled'])

    def test_high_score_closed_window_actions_reject_without_publishing_result(self):
        for creates,actions in ((True,['close','close']),(True,['done','dispatch-posted','close']),(False,['close'])):
            with self.subTest(creates=creates,actions=actions):
                request=dict(operation='terminal-complete',state=self.terminal_complete_state(),
                    input=dict(scoreFile=None,highScoreCreateSuccess=creates,highScoreActions=actions))
                if creates:request['highScoreWindowContext']=self.high_score_window_context()
                with self.assertRaises(ValueError):
                    step(request)
                self.managed.stdin.write(json.dumps(request)+'\n');self.managed.stdin.flush()
                rejected=json.loads(self.managed.stdout.readline())
                self.assertEqual(rejected['errorType'],'ArgumentException')
                self.assertNotIn('state',rejected);self.assertNotIn('scoreUpdate',rejected)
        valid=dict(operation='terminal-complete',state=self.terminal_complete_state(),
            input=dict(scoreFile=None,highScoreCreateSuccess=True),highScoreWindowContext=self.high_score_window_context())
        self.assertTrue(self.managed_step(valid)['scoreWindow']['open'])

    def test_high_score_unavailable_paint_resources_refuse_after_staging_atomically(self):
        state=self.terminal_complete_state()
        self.assertEqual(bytes.fromhex(state['data'])[0x413c:0x4144],bytes(8))
        request=dict(operation='terminal-complete',state=state,
            input=dict(scoreFile=None,highScoreCreateSuccess=True,highScoreActions=['paint']),
            highScoreWindowContext=self.high_score_window_context(),highScorePaintContext=self.score_paint_context())
        with self.assertRaisesRegex(ValueError,'cached DCs'):step(request)
        refused=self.managed_step(request)
        self.assertIn('1058:1e92',refused['unsupported'])
        for key in ('data','records','nextHandle'):self.assertEqual(refused['state'][key],state[key],key)
        self.assertEqual(refused['messages'],[]);self.assertEqual(refused['randomDraws'],[])
        self.assertIsNone(refused['scoreUpdate']);self.assertIsNone(refused['scoreWindow'])
        self.assertEqual(refused['terminalCleanup']['freeOrder'],[])
        self.assertEqual(refused['terminalPhase']['hostCalls'],[])
        self.assertEqual(refused['scoreWindowPaints'],[])

    def score_update_state(self,winner=False,difficulty=0,xp=100,clock=600,name='Native score'):
        source=self.traces[5]['before'];data=bytearray.fromhex(source['data'])
        data[0x4eb7]=(data[0x4eb7]&254)|int(winner)
        struct.pack_into('<H',data,0x4c60,difficulty);struct.pack_into('<I',data,0x4d06,xp);struct.pack_into('<I',data,0x3cfa,clock)
        data[0x40ae:0x40ae+80]=name.encode('ascii')+bytes(80-len(name))
        data[0x4d8e:0x4d8e+40]=b'a test foe'+bytes(30)
        return dict(source,data=data.hex(),records=dict(source['records']))

    def test_score_update_native_file_codec_and_score_ownership(self):
        state=self.score_update_state();request=dict(operation='score-update',state=state,input=dict(scoreFile=None))
        made=step(request);self.assertEqual(made['result'],1)
        encoded=bytes.fromhex(made['scoreUpdate']['file']);self.assertEqual(len(encoded),1760)
        self.assertEqual(made['scoreUpdate']['table'],made['scoreUpdate']['file'])
        plain=bytes(value^0x55 for value in encoded)
        self.assertEqual(plain[:12],b'Native score')
        for payload in (None,'','abcd',(bytes([0x55])*1760).hex()):
            with self.subTest(payloadLength=None if payload is None else len(payload)//2):
                native=step(dict(request,input=dict(scoreFile=payload)))
                self.assertEqual(native['scoreUpdate']['file'],made['scoreUpdate']['file'])
                self.assertEqual(native['state']['records'],state['records'])
                self.assertEqual(native['randomDraws'],[])
                before=bytes.fromhex(state['data']);after=bytes.fromhex(native['state']['data'])
                self.assertLessEqual({i for i in range(0x6000) if before[i]!=after[i]},set(range(0x41e0,0x48c0)))
        failed=step(dict(request,input=dict(scoreFile=None,writeOpenSuccess=False)))
        self.assertEqual(failed['result'],1);self.assertIsNone(failed['scoreUpdate']['file'])
        self.assertEqual(bytes.fromhex(failed['scoreUpdate']['table']),plain)
        self.assertEqual(len(failed['messages']),1)
        # A full original-format table of better winners rejects an inferior
        # death score: the native return is0 and no write/open-for-write occurs.
        table=bytearray(1760)
        for index in range(10):
            struct.pack_into('<III',table,index*176+80,0x7fffffff,0xffffffff,0)
            table[index*176+92]=7
        rejected=step(dict(request,input=dict(scoreFile=bytes(value^0x55 for value in table).hex())))
        self.assertEqual(rejected['result'],0)
        self.assertFalse(any(item.get('mode')=='w+b' for item in rejected['scoreUpdate']['operations']))
        self.assertEqual(bytes.fromhex(rejected['scoreUpdate']['table']),bytes(table))
        # Original2682 tests only ftell's AX: a high-word file extension is
        # ignored on read, and retained byte-for-byte if ranking rejects it.
        oversized=bytes(value^0x55 for value in table)+bytes(65536)
        rejected_long=step(dict(request,input=dict(scoreFile=oversized.hex())))
        self.assertEqual(rejected_long['result'],0)
        self.assertEqual(rejected_long['scoreUpdate']['file'],oversized.hex())
        self.assertEqual(rejected_long['scoreUpdate']['table'],rejected['scoreUpdate']['table'])

    def test_score_update_original_ranking_differential(self):
        seed=step(dict(operation='score-update',state=self.score_update_state(),input=dict(scoreFile=None)))['scoreUpdate']['file']
        scenarios=[]
        for winner in (False,True):
            for difficulty in range(4):
                scenarios.append((winner,difficulty,100,600,seed,True))
        better=bytearray(1760)
        for index in range(10):
            struct.pack_into('<III',better,index*176+80,0x7fffffff,0xffffffff,0)
            better[index*176+92]=7
        full_better=bytes(value^0x55 for value in better).hex()
        scenarios.extend(((False,0,0,0,None,True),(True,3,0xffffffff,0xffffffff,'abcd',True),
            (False,0,100,599,seed,True),(False,0,100,601,seed,True),(False,0,101,600,seed,True),
            (False,0,100,600,None,False),(False,0,100,600,seed,False),(False,0,100,600,full_better,True),
            (True,0,100,600,full_better,True),(False,0,0x80000000,600,seed,True),
            (False,0,0x7fffffff,600,seed,True),
            (False,0,101,600,seed+bytes(65536).hex(),True),
            (False,0,100,600,full_better+bytes(65536).hex(),True)))
        for winner,difficulty,xp,clock,payload,write_success in scenarios:
            with self.subTest(winner=winner,difficulty=difficulty,xp=xp,clock=clock,write=write_success):
                state=self.score_update_state(winner,difficulty,xp,clock)
                request=dict(operation='score-update',state=state,input=dict(scoreFile=payload,writeOpenSuccess=write_success))
                native,managed=self.compare(request)
                self.assertEqual(native['scoreUpdate']['file'],managed['scoreUpdate']['file'])
                self.assertEqual(native['scoreUpdate']['table'],managed['scoreUpdate']['table'])

    def test_score_update_unreadable_existing_file_preserves_or_replaces_actual_bytes(self):
        state=self.score_update_state()
        seed=step(dict(operation='score-update',state=state,input=dict(scoreFile=None)))['scoreUpdate']['file']
        for write_success in (False,True):
            with self.subTest(writeOpenSuccess=write_success):
                request=dict(operation='score-update',state=state,
                    input=dict(scoreFile=seed,readOpenSuccess=False,writeOpenSuccess=write_success))
                native,managed=self.compare(request)
                self.assertEqual(native['scoreUpdate']['file'],managed['scoreUpdate']['file'])
                operations=native['scoreUpdate']['operations']
                self.assertEqual(operations[0]['mode'],'r+b');self.assertFalse(operations[0]['success'])
                self.assertFalse(any(row['operation']=='read' for row in operations))
                self.assertEqual(operations[1]['success'],write_success)
                if not write_success:
                    self.assertEqual(native['scoreUpdate']['file'],seed)
                    self.assertEqual(native['scoreUpdate']['table'],bytes(value^0x55 for value in bytes.fromhex(seed)).hex())
                else:self.assertEqual(native['scoreUpdate']['file'],native['scoreUpdate']['table'])

    def test_score_update_purse_bank_wrap_empty_name_and_stale_flags(self):
        for bank in (0,99,100,0x7fffffff,0x80000000,0xfffffff0):
            with self.subTest(bank=bank):
                state=self.bank_state('purse-mixed');data=bytearray.fromhex(state['data'])
                struct.pack_into('<I',data,0x4c62,bank);state=dict(state,data=data.hex())
                native,managed=self.compare(dict(operation='score-update',state=state,input=dict(scoreFile=None)))
                self.assertEqual(native['scoreUpdate']['file'],managed['scoreUpdate']['file'])
        for name in ('','A'):
            with self.subTest(name=name):
                state=self.score_update_state(winner=True,difficulty=1,name=name)
                table=bytearray(1760)
                for index in range(10):
                    table[index*176+92]=0xf0
                    struct.pack_into('<H',table,index*176+94,0xffff)
                native,managed=self.compare(dict(operation='score-update',state=state,
                    input=dict(scoreFile=bytes(value^0x55 for value in table).hex())))
                self.assertEqual(native['scoreUpdate']['file'],managed['scoreUpdate']['file'])
                plain=bytes(value^0x55 for value in bytes.fromhex(native['scoreUpdate']['table']))
                self.assertEqual(plain[92],0xf3)
                self.assertEqual(struct.unpack_from('<H',plain,94)[0],0xe000)
                self.assertEqual(bytes.fromhex(native['state']['data'])[0x40ae:0x40fe],bytes.fromhex(state['data'])[0x40ae:0x40fe])

    def test_ordered_target_producers_finish_item_and_continue_descriptors_without_cursor(self):
        for index in (2,3,6,7,13,15,16,23,24,28,29,31,33,34,35):
            with self.subTest(index=index):
                state,handle=self.inventory_transfer_state(1,2)
                state=step(dict(operation='inventory-transfer',state=state,input=dict(handle=handle,destination='hand')))['state']
                state=dict(state,records=dict(state['records']));data=bytearray.fromhex(state['data']);struct.pack_into('<H',data,0x4d00,0)
                raw=bytearray.fromhex(state['records'][str(handle)])[:12]+bytearray([0x5a]*140);raw[10]=0xe2;struct.pack_into('<I',raw,2,0x89abcdef)
                name=state['nextHandle'];state['records'][str(name)]=b'A targeting item\0'.hex();state['nextHandle']=name+2;struct.pack_into('<H',raw,6,name)
                struct.pack_into('<5H',raw,12,0x1069,0,index,0x1234,0x5678)
                struct.pack_into('<5H',raw,22,0x1003,0,1,0x1111,0x2222)
                state['data']=data.hex();state['records'][str(handle)]=raw.hex()
                native,_=self.compare(dict(operation='item-use-command',state=state,input=dict(selectionIndex=7)))
                after=bytes.fromhex(native['state']['data']);self.assertNotIn(str(handle),native['state']['records'])
                self.assertEqual(struct.unpack_from('<HH',after,0x32a),(0x29,0));self.assertEqual(struct.unpack_from('<H',after,0x32e)[0],100)
                self.assertEqual(struct.unpack_from('<H',after,0x830)[0],index);self.assertEqual(struct.unpack_from('<H',after,0x4c28)[0],0)
                self.assertEqual(after[0x4d00:0x4d02],bytes(2));self.assertEqual(after[0x3cfa:0x3cfe],data[0x3cfa:0x3cfe])

    def test_ordered_target_producer_mixtures_pending_overwrite_and_continuations(self):
        cases=(('target-then-scalar',1,[(105,2),(3,1)],False),('ordinary-client',1,[(105,2),(3,1)],False),('last-target-wins',1,[(105,2),(105,6)],True),
            ('scheduled-after-target',1,[(105,2),(0x8023,65535),(3,1)],True),
            ('cooldown-skipped-target',1,[(0x4069,3),(105,2)],True),('kind5-cost50',5,[(105,2),(3,1)],True),
            ('blocking-identify',1,[(105,2),(105,10)],None),('scheduled105',1,[(105,2),(0x8069,2)],None))
        for label,kind,effects,cancel in cases:
            with self.subTest(case=label):
                state,handle=self.inventory_transfer_state(kind,10 if kind==5 else 2)
                state=step(dict(operation='inventory-transfer',state=state,input=dict(handle=handle,destination='hand')))['state']
                state=dict(state,records=dict(state['records']));data=bytearray.fromhex(state['data']);struct.pack_into('<H',data,0x4d00,0);struct.pack_into('<HH',data,0x412c,2048,2048)
                if label=='ordinary-client':struct.pack_into('<HH',data,0x412c,struct.unpack_from('<H',data,0x495e)[0]*32,struct.unpack_from('<H',data,0x4d68)[0]*32)
                raw=bytearray.fromhex(state['records'][str(handle)])[:12]+bytearray(10*len(effects));raw[10]=(len(effects)<<4)|len(effects)
                for i,(effect,param) in enumerate(effects):
                    struct.pack_into('<5H',raw,12+i*10,0x1000|effect,40 if effect&0x8000 else 0,param,0x1234,0x5678)
                    if effect&0x4000:struct.pack_into('<I',raw,18+i*10,struct.unpack_from('<I',data,0x3cfa)[0])
                state['data']=data.hex();state['records'][str(handle)]=raw.hex()
                if cancel is None:
                    if label=='blocking-identify':
                        # Preserve the original partial1522 request as a recovered
                        # pending modal; its earlier target must not consume the item.
                        pending=self.managed_step(dict(operation='item-use-selection',state=state,input=dict(selectionIndex=7)))
                        self.assertIsNone(pending['unsupported'])
                        pending_data=bytes.fromhex(pending['state']['data'])
                        self.assertEqual(struct.unpack_from('<H',pending_data,0x3d66)[0],15)
                        self.assertEqual(struct.unpack_from('<H',pending_data,0x4c28)[0],handle)
                        self.assertEqual(pending_data[0x3cfa:0x3cfe],data[0x3cfa:0x3cfe])
                        self.assertIn(str(handle),pending['state']['records'])
                        self.assertEqual(pending['randomDraws'],[])
                        # Same state/selection through actual whole resource131 INIT.
                        self.compare(dict(operation='item-use-command',state=state,input=dict(selectionIndex=7)))
                        # Existing explicit partial-dialog Cancel contract remains
                        # a native1522 composition, not a full Win16 modal claim.
                        completed,_=self.compare(dict(operation='item-use-selection',state=state,
                            input=dict(selectionIndex=7,cancelIdentify=True)))
                        self.assertNotIn(str(handle),completed['state']['records'])
                        self.assertEqual(struct.unpack_from('<H',bytes.fromhex(completed['state']['data']),0x32e)[0],100)
                    else:
                        refused=self.managed_step(dict(operation='item-use-selection',state=state,input=dict(selectionIndex=7)))
                        self.assertIn('1080:0332',refused['unsupported'])
                        for field in ('data','records','nextHandle'):self.assertEqual(refused['state'][field],state[field])
                        self.assertEqual(refused['messages'],[]);self.assertEqual(refused['randomDraws'],[])
                    continue
                initial,_=self.compare(dict(operation='item-use-command',state=state,input=dict(selectionIndex=7)))
                after=bytes.fromhex(initial['state']['data']);self.assertEqual(struct.unpack_from('<H',after,0x32e)[0],50 if kind==5 else 100)
                self.assertEqual(struct.unpack_from('<H',after,0x830)[0],6 if label=='last-target-wins' else 2)
                inputs=dict(selectionIndex=7,animationClockCentiseconds=list(range(0,102400,100)))
                if cancel:inputs['cancel']=True
                else:inputs['target']=[data[0x4d1d],data[0x4d1c]]
                native,_=self.compare(dict(operation='item-use-command',state=state,input=inputs))
                self.assertTrue(native['oracleContract']['wholeInitialCommand']);self.assertFalse(native['oracleContract']['wholeTargetLifecycle'])
                self.assertEqual(len(native['targetPrompts']),2 if label=='last-target-wins' else 1)

    def test_ordered_target_item_phase_two_closes_real_shop_before_queued_return(self):
        for kind,subtype,mode in ((1,2,64),(5,10,6)):
            with self.subTest(kind=kind):
                source=dict(self.traces[0]['before'],records=dict(self.traces[0]['before']['records']))
                data=bytearray.fromhex(source['data']);struct.pack_into('<H',data,0x5ae,65535);source['data']=data.hex()
                made=step(dict(operation='item-factory',state=source,input=dict(kind=kind,subtype=subtype,mode=mode,depth=8,attachToBag=True)))
                handle=made['result'];candidate=step(dict(operation='inventory-transfer',state=made['state'],input=dict(handle=handle,destination='hand')))['state']
                candidate=dict(candidate,records=dict(candidate['records']));data=bytearray.fromhex(candidate['data'])
                item=bytearray.fromhex(candidate['records'][str(handle)])[:12]+bytearray(20);item[10]=0x22
                struct.pack_into('<5H',item,12,0x1069,0,3,0x1234,0x5678);struct.pack_into('<5H',item,22,0x1003,0,1,0,0)
                candidate['records'][str(handle)]=item.hex()
                y,x=data[0x4d1c:0x4d1e];nx=x+1 if x<63 else x-1;action=3 if nx>x else 7
                index=next(i for i in range(1,256) if struct.unpack_from('<H',data,0x4960+i*2)[0]==0)
                obj=candidate['nextHandle'];candidate['nextHandle']=obj+2;candidate['records'][str(obj)]=bytes((0,0,0,0,0,12,0,0)).hex()
                struct.pack_into('<H',data,0x4960+index*2,obj)
                origin=0xce2+(y*64+x)*3;target=0xce2+(y*64+nx)*3
                data[origin:origin+3]=bytes((1,0,0));data[target:target+3]=bytes((1,1,index));data[0x4d1e:0x4d20]=bytes((y,x))
                for offset,value in ((0x4d88,1),(0x4d8a,0),(0x4cbc,0),(0x508,0)):struct.pack_into('<H',data,offset,value)
                candidate['data']=data.hex();candidate=step(dict(operation='queued-movement',state=candidate,input=dict(action=action)))['state']
                data=bytearray.fromhex(candidate['data']);self.assertEqual(data[0x4eb6],2);struct.pack_into('<H',data,0x4d00,0);candidate['data']=data.hex()
                stock=struct.unpack_from('<H',data,0x52e)[0];self.assertNotEqual(stock,0)
                native,_=self.compare(dict(operation='item-use-command',state=candidate,input=dict(selectionIndex=7,localDateTime='1993-08-07T14:22:09+00:00')))
                after=bytes.fromhex(native['state']['data']);self.assertEqual(after[0x4eb6],1);self.assertEqual(struct.unpack_from('<H',after,0x5ae)[0],65535)
                self.assertEqual(struct.unpack_from('<H',after,0x52e)[0],stock);self.assertEqual(struct.unpack_from('<H',after,0x32c)[0],0)
                self.assertEqual(struct.unpack_from('<H',after,0x32a)[0],0x29);self.assertEqual(struct.unpack_from('<H',after,0x830)[0],3)
                self.assertEqual(struct.unpack_from('<H',after,0x32e)[0],50 if kind==5 else 100)
                self.assertEqual(str(handle) in native['state']['records'],kind==5)

    def test_former_attribute_item_controls_distinguish_native_targets_from_other_producers(self):
        for subtype in (29,34):
            with self.subTest(subtype=subtype):
                state,handle=self.inventory_transfer_state(1,subtype)
                state=step(dict(operation='inventory-transfer',state=state,input=dict(handle=handle,destination='hand')))['state']
                raw=bytearray.fromhex(state['records'][str(handle)]);raw[16]=(raw[16]+1)&255;struct.pack_into('<H',raw,12,0x1069)
                state=dict(state,records=dict(state['records'],**{str(handle):raw.hex()}))
                if subtype==34:
                    self.assertEqual(struct.unpack_from('<H',raw,16)[0],65533)
                    refused=self.managed_step(dict(operation='item-use-selection',state=state,input=dict(selectionIndex=7)))
                    self.assertIsNotNone(refused['unsupported'])
                    for field in ('data','records','nextHandle'):self.assertEqual(refused['state'][field],state[field])
                    continue
                self.assertEqual(struct.unpack_from('<H',raw,16)[0],2)
                native,_=self.compare(dict(operation='item-use-command',state=state,input=dict(selectionIndex=7)))
                self.assertNotIn(str(handle),native['state']['records']);self.assertEqual(struct.unpack_from('<H',bytes.fromhex(native['state']['data']),0x830)[0],2)

    def test_contextual_item_callbacks_reuse_native_map_and_detection_operations(self):
        for effect,param,animation in ((58,1,0),(58,65535,0),(92,0,1),(93,1,1),(93,65535,0),(95,0,1)):
            with self.subTest(effect=effect,parameter=param):
                state,handle=self.inventory_transfer_state(1,2)
                state=step(dict(operation='inventory-transfer',state=state,input=dict(handle=handle,destination='hand')))['state']
                state=dict(state,records=dict(state['records']));data=bytearray.fromhex(state['data']);raw=bytearray.fromhex(state['records'][str(handle)])[:22]
                struct.pack_into('<H',data,0xb6,animation);raw[10]=0x11
                struct.pack_into('<5H',raw,12,0x1000|effect,0,param,0x1234,0x5678)
                state['data']=data.hex();state['records'][str(handle)]=raw.hex()
                native,_=self.compare(dict(operation='item-use-command',state=state,input=dict(selectionIndex=7,animationClockCentiseconds=list(range(0,102400,100)))))
                self.assertEqual(native['nativeDrawingCalls'],1 if effect in (92,95) or effect==93 and param==1 else 0)

    def test_ordered_phase_door_producer_uses_properties_not_scroll_profile(self):
        state,handle=self.inventory_transfer_state(1,2)
        state=step(dict(operation='inventory-transfer',state=state,input=dict(handle=handle,destination='hand')))['state']
        state=dict(state,records=dict(state['records']));data=bytearray.fromhex(state['data'])
        struct.pack_into('<H',data,0xb6,0);struct.pack_into('<H',data,0x4d00,0)
        raw=bytearray.fromhex(state['records'][str(handle)])[:12]+bytearray(10)
        raw[10]=0x11;struct.pack_into('<I',raw,2,0x89abcdef)
        struct.pack_into('<5H',raw,12,0x1069,123,4,0xffff,0x9876)
        state['data']=data.hex();state['records'][str(handle)]=raw.hex()
        native,_=self.compare(dict(operation='item-use-command',state=state,input=dict(selectionIndex=7)))
        self.assertEqual(native['nativeAnimationClockCalls'],0)
        self.assertEqual(native['nativeEffectDispatches'],[105])
        self.assertNotIn(str(handle),native['state']['records'])

    def test_ordered_phase_door_valid_property_variants_animation_and_retention(self):
        for kind,subtype in ((1,2),(2,6),(2,8),(5,10)):
            source,handle=self.inventory_transfer_state(kind,subtype)
            source=step(dict(operation='inventory-transfer',state=source,input=dict(handle=handle,destination='hand')))['state']
            for animation in (0,1):
                for consume in (False,True):
                    with self.subTest(kind=kind,subtype=subtype,animation=animation,consume=consume):
                        state=dict(source,records=dict(source['records']));data=bytearray.fromhex(state['data'])
                        struct.pack_into('<H',data,0xb6,animation);struct.pack_into('<H',data,0x4d00,0)
                        raw=bytearray.fromhex(state['records'][str(handle)])[:12]+bytearray([0x5a]*140)
                        raw[10]=0xe1;raw[8]=(0x44 if kind in (1,2) else 4)|(16 if consume else 0)
                        struct.pack_into('<I',raw,2,0xabcdef01)
                        if kind in (1,2):
                            name=state['nextHandle'];state['nextHandle']+=2;state['records'][str(name)]=b'A noncanonical Phase Door item\0'.hex();struct.pack_into('<H',raw,6,name)
                        struct.pack_into('<5H',raw,12,0x1069,65535,4,0xffff,0x9876)
                        state['data']=data.hex();state['records'][str(handle)]=raw.hex()
                        native,managed=self.compare(dict(operation='item-use-command',state=state,input=dict(selectionIndex=7)))
                        after=bytes.fromhex(native['state']['data'])
                        self.assertEqual(native['nativeAnimationClockCalls'],0)
                        self.assertEqual(native['nativeDrawingCalls'],2) # Two3854 entries; pixels/waits remain the declared presentation boundary.
                        self.assertGreater(len(native['randomDraws']),0)
                        self.assertNotEqual(after[0x4d1c:0x4d1e],data[0x4d1c:0x4d1e])
                        self.assertEqual(struct.unpack_from('<I',after,0x3cfa)[0]-struct.unpack_from('<I',data,0x3cfa)[0],50 if kind==5 else 100)
                        self.assertEqual(after[0x4d00:0x4d02],bytes(2))
                        self.assertEqual(str(handle) in native['state']['records'],not consume)
                        if not consume:self.assertEqual(native['state']['records'][str(handle)],raw.hex())

    def test_ordered_phase_door_mixtures_cooldown_and_real_merchant(self):
        cases=[('scalar-before',[(3,1),(105,4)]),('scalar-after',[(105,4),(3,1)]),('twice',[(105,4),(105,4)]),
               ('heal-before',[(100,20),(105,4)]),('heal-after',[(105,4),(100,20)]),
               ('target-before',[(105,3),(105,4)]),('target-after',[(105,4),(105,3)]),
               ('scheduled-before',[(0x8023,65535),(105,4)]),('scheduled-after',[(105,4),(0x8023,65535)]),
               ('cooldown-equal',[(0x4069,4),(3,1)]),('cooldown-expired',[(0x4069,4),(3,1)])]
        source,handle=self.inventory_transfer_state(1,2)
        source=step(dict(operation='inventory-transfer',state=source,input=dict(handle=handle,destination='hand')))['state']
        for label,effects in cases:
            with self.subTest(case=label):
                state=dict(source,records=dict(source['records']));data=bytearray.fromhex(state['data']);struct.pack_into('<H',data,0xb6,1)
                raw=bytearray.fromhex(state['records'][str(handle)])[:12]+bytearray(10*len(effects));raw[10]=(len(effects)<<4)|len(effects)
                for i,(effect,param) in enumerate(effects):
                    struct.pack_into('<5H',raw,12+i*10,0x1000|effect,40 if effect&0x8000 else 4,param,8 if effect==100 else 0xffff,0)
                    if effect&0x4000:struct.pack_into('<I',raw,18+i*10,struct.unpack_from('<I',data,0x3cfa)[0]-(label=='cooldown-expired'))
                state['data']=data.hex();state['records'][str(handle)]=raw.hex();inputs=dict(selectionIndex=7)
                if 'heal' in label:inputs['animationClockCentiseconds']=[0,100]
                native,_=self.compare(dict(operation='item-use-command',state=state,input=inputs))
                self.assertEqual(native['nativeAnimationClockCalls'],2 if 'heal' in label else 0)
                if label=='cooldown-equal':self.assertEqual(native['randomDraws'],[])
                if label.startswith('target'):
                    self.assertEqual(bytes.fromhex(native['state']['data'])[0x3cfa:0x3cfe],data[0x3cfa:0x3cfe])
                    self.assertFalse(native['oracleContract']['wholeTargetLifecycle'])
        shop,handle=self.junk_sale_state(kind=2,subtype=6,shop=0)
        shop=step(dict(operation='inventory-transfer',state=shop,input=dict(handle=handle,destination='hand')))['state']
        shop=dict(shop,records=dict(shop['records']));raw=bytearray.fromhex(shop['records'][str(handle)]);struct.pack_into('<HH',raw,18,0xffff,0xabcd)
        shop['records'][str(handle)]=raw.hex();native,_=self.compare(dict(operation='item-use-command',state=shop,input=dict(selectionIndex=7)))
        self.assertEqual(bytes.fromhex(native['state']['data'])[0x4eb6],2)
        self.assertEqual(bytes.fromhex(native['state']['data'])[0x5ae:0x5b0],bytes.fromhex(shop['data'])[0x5ae:0x5b0])

    def test_ordered_shield_and_resistance_producers_match_whole_native_use(self):
        scenarios=((7,0,0),(65535,32767,0),(65526,65535,0),(1,1,1))
        for kind,subtype in ((1,2),(2,8)):
            source,handle=self.inventory_transfer_state(kind,subtype)
            source=step(dict(operation='inventory-transfer',state=source,input=dict(handle=handle,destination='hand')))['state']
            for producer in (5,18,19,20,21,22):
                for level,counter,animation in scenarios:
                    with self.subTest(kind=kind,producer=producer,level=level,counter=counter,animation=animation):
                        state=dict(source,records=dict(source['records']));data=bytearray.fromhex(state['data'])
                        offset=0x4d0e if producer==5 else 0x4918+(producer-18)*2
                        struct.pack_into('<HH',data,0x4d04,level,0);struct.pack_into('<H',data,offset,counter)
                        struct.pack_into('<H',data,0xb6,animation)
                        raw=bytearray.fromhex(state['records'][str(handle)])[:12]+bytearray([0x5a]*140)
                        raw[10]=0xe2;raw[8]=0x54;struct.pack_into('<I',raw,2,0xabcdef01)
                        name=state['nextHandle'];state['nextHandle']+=2;state['records'][str(name)]=b'Uncatalogued shield resistance item\0'.hex();struct.pack_into('<H',raw,6,name)
                        struct.pack_into('<5H',raw,12,0x1069,123,producer,0xffff,0x9876)
                        struct.pack_into('<5H',raw,22,0x1065,0,0,0,0)
                        state['data']=data.hex();state['records'][str(handle)]=raw.hex();inputs=dict(selectionIndex=7)
                        if animation:inputs['animationClockCentiseconds']=[0,1000]
                        native,_=self.compare(dict(operation='item-use-command',state=state,input=inputs))
                        after=bytes.fromhex(native['state']['data'])
                        self.assertEqual(struct.unpack_from('<H',after,offset)[0],(counter+(6 if producer==5 else 1))&65535)
                        self.assertNotIn(str(handle),native['state']['records'])
                        self.assertEqual(struct.unpack_from('<H',after,0x4c28)[0],0)
                        self.compare(dict(operation='player-expiry',state=native['state'],input=dict(elapsed=30)))

    def test_ordered_shield_cap_uses_native_type_parameter_qualifier(self):
        source,handle=self.inventory_transfer_state(2,4)
        source=step(dict(operation='inventory-transfer',state=source,input=dict(handle=handle,destination='hand')))['state']
        for count in (4,5):
            for arguments in ((0,0),(123,456)):
                with self.subTest(shields=count,arguments=arguments):
                    state=dict(source,records=dict(source['records']));data=bytearray.fromhex(state['data'])
                    struct.pack_into('<H',data,0xb6,1);struct.pack_into('<5H',data,0x4e1e,20,3,65530,*arguments)
                    queue=state['nextHandle'];state['nextHandle']+=2;struct.pack_into('<H',data,0x4ce6,queue)
                    state['records'][str(queue)]=(struct.pack('<HH',count-1,count-1)+struct.pack('<5H',20,3,65530,*arguments)*(count-1)).hex()
                    raw=bytearray.fromhex(state['records'][str(handle)]);struct.pack_into('<5H',raw,12,0x1069,0,5,65535,0x1234)
                    state['records'][str(handle)]=raw.hex();state['data']=data.hex();inputs=dict(selectionIndex=7)
                    if count<5:inputs['animationClockCentiseconds']=[0,1000]
                    native,_=self.compare(dict(operation='item-use-command',state=state,input=inputs))
                    self.assertEqual(bool(native['randomDraws']),count<5)

    def test_ordered_shield_resistance_mixtures_cooldown_and_phase_two(self):
        source,handle=self.inventory_transfer_state(2,4)
        source=step(dict(operation='inventory-transfer',state=source,input=dict(handle=handle,destination='hand')))['state']
        cases=(('both',[5,18]),('reverse',[22,5]),('twice-shield',[5,5]),('twice-resistance',[19,19]),
               ('identify',[5,10]),('identify-first',[10,5]),('equal',[18]),('expired',[21]))
        for label,producers in cases:
            with self.subTest(case=label):
                state=dict(source,records=dict(source['records']));data=bytearray.fromhex(state['data']);struct.pack_into('<H',data,0xb6,1)
                raw=bytearray.fromhex(state['records'][str(handle)])[:12]+bytearray(10*len(producers));raw[10]=len(producers)*17
                now=struct.unpack_from('<I',data,0x3cfa)[0]
                for i,producer in enumerate(producers):
                    struct.pack_into('<5H',raw,12+i*10,0x5069 if label in ('equal','expired') else 0x1069,40,producer,0xffff,0xabcd)
                    if label in ('equal','expired'):struct.pack_into('<I',raw,18+i*10,now if label=='equal' else now-1)
                state['data']=data.hex();state['records'][str(handle)]=raw.hex();inputs=dict(selectionIndex=7)
                animations=sum(producer in (5,18,19,20,21,22) for producer in producers) if label!='equal' else 0
                if animations:inputs['animationClockCentiseconds']=[value for i in range(animations) for value in (i*1000,(i+1)*1000)]
                if 10 in producers:inputs['identifySelections']=[0 if label=='identify-first' else None]
                native,_=self.compare(dict(operation='item-use-command',state=state,input=inputs))
                self.compare(dict(operation='player-expiry',state=native['state'],input=dict(elapsed=30)))
        shop,handle=self.junk_sale_state(kind=2,subtype=4,shop=0)
        shop=step(dict(operation='inventory-transfer',state=shop,input=dict(handle=handle,destination='hand')))['state']
        for producer in (5,18,19,20,21,22):
            with self.subTest(phaseTwoProducer=producer):
                state=dict(shop,records=dict(shop['records']));data=bytearray.fromhex(state['data']);struct.pack_into('<H',data,0xb6,1)
                raw=bytearray.fromhex(state['records'][str(handle)]);struct.pack_into('<5H',raw,12,0x1069,123,producer,0xffff,0xabcd)
                state['data']=data.hex();state['records'][str(handle)]=raw.hex()
                native,_=self.compare(dict(operation='item-use-command',state=state,input=dict(selectionIndex=7)))
                after=bytes.fromhex(native['state']['data']);self.assertEqual(after[0x4eb6],2)
                self.assertEqual(after[0x522:0x530],data[0x522:0x530]);self.assertEqual(after[0x5ae:0x5b2],data[0x5ae:0x5b2])

    def test_ordered_shield_resistance_keeps_due_expiry_tail_messages(self):
        source,handle=self.inventory_transfer_state(2,4)
        source=step(dict(operation='inventory-transfer',state=source,input=dict(handle=handle,destination='hand')))['state']
        for producer in (5,18,19,20,21,22):
            with self.subTest(producer=producer):
                state=dict(source,records=dict(source['records']));data=bytearray.fromhex(state['data'])
                struct.pack_into('<H',data,0xb6,0);struct.pack_into('<H',data,0x4d0e,6)
                struct.pack_into('<5H',data,0x4e1e,1,3,65530,0,0)
                data[0x4c56:0x4c59]=bytes((11,4,9));clock=struct.unpack_from('<I',data,0x3cfa)[0]
                struct.pack_into('<I',data,0x3cfa,clock//600*600+590)
                raw=bytearray.fromhex(state['records'][str(handle)]);struct.pack_into('<5H',raw,12,0x1069,123,producer,0xffff,0xabcd)
                state['data']=data.hex();state['records'][str(handle)]=raw.hex()
                native,_=self.compare(dict(operation='item-use-command',state=state,input=dict(selectionIndex=7)))
                self.assertGreaterEqual(len(native['messages']),2)

    def test_ordered_timed_spell_producers_counter_queue_and_expiry(self):
        for kind,subtype in ((1,2),(2,8)):
            source,handle=self.inventory_transfer_state(kind,subtype)
            source=step(dict(operation='inventory-transfer',state=source,input=dict(handle=handle,destination='hand')))['state']
            for producer in (8,11):
                for counter in (0,1,0xffff,0x7fff,0x8000):
                    for animation in (0,1):
                        with self.subTest(kind=kind,producer=producer,counter=counter,animation=animation):
                            state=dict(source,records=dict(source['records']));data=bytearray.fromhex(state['data'])
                            offset=0x4942 if producer==8 else 0x492e
                            struct.pack_into('<H',data,offset,counter);struct.pack_into('<H',data,0xb6,animation)
                            raw=bytearray.fromhex(state['records'][str(handle)])[:12]+bytearray([0x5a]*140);raw[10]=0xe2;raw[8]=0x44 if counter==1 else 0x54
                            struct.pack_into('<I',raw,2,0xabcdef01);name=state['nextHandle'];state['nextHandle']+=2;state['records'][str(name)]=b'Uncatalogued timed spell item\0'.hex();struct.pack_into('<H',raw,6,name)
                            struct.pack_into('<5H',raw,12,0x1069,123,producer,0xffff,0x9876);struct.pack_into('<5H',raw,22,0x1065,0,0,0,0)
                            state['data']=data.hex();state['records'][str(handle)]=raw.hex();inputs=dict(selectionIndex=7)
                            if producer==8 and animation:inputs['animationClockCentiseconds']=[0]
                            native,_=self.compare(dict(operation='item-use-command',state=state,input=inputs))
                            after=bytes.fromhex(native['state']['data']);self.assertEqual(struct.unpack_from('<H',after,offset)[0],(counter+1)&65535)
                            self.assertEqual(struct.unpack_from('<5H',after,0x4e1e),(15,93 if producer==8 else 62,65535,0,0))
                            self.assertEqual(str(handle) in native['state']['records'],counter==1)
                            expired,_=self.compare(dict(operation='player-expiry',state=native['state'],input=dict(elapsed=30)))
                            self.assertEqual(struct.unpack_from('<H',bytes.fromhex(expired['state']['data']),offset)[0],counter)

    def test_ordered_timed_spell_producers_mixtures_cooldown_and_merchant(self):
        cases=(('both',[(105,8),(105,11)],{}),('reverse',[(105,11),(105,8)],{}),
            ('twice8',[(105,8),(105,8)],{}),('twice11',[(105,11),(105,11)],{}),
            ('target',[(105,3),(105,8)],dict(cancel=True)),('identify',[(105,8),(105,10)],dict(identifySelections=[None])),
            ('scheduled-first',[(0x8023,65535),(105,8)],{}),('scheduled-last',[(105,11),(0x8023,65535)],{}),
            ('equal8',[(0x4069,8),(101,0)],{}),('expired8',[(0x4069,8),(101,0)],{}),
            ('equal11',[(0x4069,11),(101,0)],{}),('expired11',[(0x4069,11),(101,0)],{}))
        source,handle=self.inventory_transfer_state(2,8)
        source=step(dict(operation='inventory-transfer',state=source,input=dict(handle=handle,destination='hand')))['state']
        for label,effects,extra in cases:
            with self.subTest(case=label):
                state=dict(source,records=dict(source['records']));data=bytearray.fromhex(state['data']);struct.pack_into('<H',data,0xb6,1)
                raw=bytearray.fromhex(state['records'][str(handle)])[:12]+bytearray(10*len(effects));raw[10]=len(effects)*17
                now=struct.unpack_from('<I',data,0x3cfa)[0]
                for i,(effect,parameter) in enumerate(effects):
                    struct.pack_into('<5H',raw,12+i*10,0x1000|effect,40,parameter,0xffff,0xabcd)
                    if effect&0x4000:struct.pack_into('<I',raw,18+i*10,now if label.startswith('equal') else now-1)
                state['data']=data.hex();state['records'][str(handle)]=raw.hex();inputs=dict(selectionIndex=7,**extra)
                samples=sum(effect in (105,0x4069) and parameter==8 and not label.startswith('equal') for effect,parameter in effects)
                if samples:inputs['animationClockCentiseconds']=[0]*samples
                native,_=self.compare(dict(operation='item-use-command',state=state,input=inputs))
                self.compare(dict(operation='player-expiry',state=native['state'],input=dict(elapsed=30)))
        shop,handle=self.junk_sale_state(kind=2,subtype=8,shop=0)
        shop=step(dict(operation='inventory-transfer',state=shop,input=dict(handle=handle,destination='hand')))['state']
        for producer in (8,11):
            with self.subTest(shopProducer=producer):
                state=dict(shop,records=dict(shop['records']));data=bytearray.fromhex(state['data']);struct.pack_into('<H',data,0xb6,1)
                raw=bytearray.fromhex(state['records'][str(handle)]);struct.pack_into('<5H',raw,12,0x1069,123,producer,0xffff,0xabcd)
                state['data']=data.hex();state['records'][str(handle)]=raw.hex()
                native,_=self.compare(dict(operation='item-use-command',state=state,input=dict(selectionIndex=7)))
                after=bytes.fromhex(native['state']['data']);self.assertEqual(after[0x4eb6],2);self.assertEqual(after[0x522:0x530],data[0x522:0x530]);self.assertEqual(after[0x5ae:0x5b2],data[0x5ae:0x5b2])

    def test_ordered_detection_spell_producers_share_native_context_and_return_order(self):
        with gzip.open(ROOT/'analysis/recovery/episode-1-global-cache-arena-regression.json.gz','rt') as stream:source=json.load(stream)['state']
        data=bytearray.fromhex(source['data']);clock=struct.unpack_from('<I',data,0x3cfa)[0];records=dict(source['records'])
        registry=bytes.fromhex(records[str(struct.unpack_from('<H',data,0x4eba)[0])])
        for index in range(struct.unpack_from('<H',registry)[0]):
            actor=struct.unpack_from('<H',registry,4+index*2)[0];raw=bytearray.fromhex(records[str(actor)]);struct.pack_into('<I',raw,14,clock+100000);records[str(actor)]=raw.hex()
        source=dict(source,records=records)
        cases=(('one',[(105,1)],{}),('nine',[(105,9)],{}),('both',[(105,1),(105,9)],{}),
            ('reverse',[(105,9),(105,1)],{}),('scalar',[(105,9),(101,0)],{}),
            ('learning',[(104,17),(105,1)],{}),('target',[(105,3),(105,9)],dict(cancel=True)),
            ('identify',[(105,1),(105,10)],dict(identifySelections=[None])),
            ('equal',[(0x4069,9),(101,0)],{}),('expired',[(0x4069,9),(101,0)],{}))
        for kind,subtype in ((1,2),(2,9)):
            made=step(dict(operation='item-factory',state=source,input=dict(kind=kind,subtype=subtype,mode=64,depth=3,attachToBag=True)))
            handle=made['result'];original=step(dict(operation='inventory-transfer',state=made['state'],input=dict(handle=handle,destination='hand')))['state']
            for animation in (0,1):
                for label,effects,extra in cases:
                    with self.subTest(kind=kind,animation=animation,case=label):
                        state=dict(original,records=dict(original['records']));data=bytearray.fromhex(state['data']);struct.pack_into('<H',data,0xb6,animation)
                        raw=bytearray.fromhex(state['records'][str(handle)])[:12]+bytearray([0x5a]*140);raw[10]=0xe0|len(effects);raw[8]=0x44 if label=='reverse' else 0x54
                        struct.pack_into('<I',raw,2,0x89abcdef);name=state['nextHandle'];state['nextHandle']+=2;state['records'][str(name)]=b'Uncatalogued detection item\0'.hex();struct.pack_into('<H',raw,6,name)
                        now=struct.unpack_from('<I',data,0x3cfa)[0]
                        for i,(effect,param) in enumerate(effects):
                            struct.pack_into('<5H',raw,12+i*10,0x1000|effect,123,param,0xffff,0x9876)
                            if effect==0x4069:struct.pack_into('<I',raw,18+i*10,now if label=='equal' else now-1)
                        state['records'][str(handle)]=raw.hex();state['data']=data.hex()
                        #2096 is the existing native GDI/wait boundary; this single
                        #BEFORE sample initializes only the managed presentation, not gameplay RNG.
                        inputs=dict(selectionIndex=7,**extra)
                        samples=sum(effect in (105,0x4069) and param in (1,9) and label!='equal' for effect,param in effects) if animation else 0
                        if samples:inputs['animationClockCentiseconds']=[0]*samples
                        native,_=self.compare(dict(operation='item-use-command',state=state,input=inputs))
                        self.assertTrue(native['oracleContract']['wholeInitialCommand'])
                        self.assertEqual(native['nativeAnimationClockCalls'],0)
                        if any(param==9 and effect==105 for effect,param in effects) or label=='expired':self.assertGreater(len(native['randomDraws']),0)

    def test_detection_canonical_scroll_and_former_monster_variant(self):
        for subtype in (9,8):
            source,handle=self.inventory_transfer_state(2,subtype)
            source=step(dict(operation='inventory-transfer',state=source,input=dict(handle=handle,destination='hand')))['state']
            for animation in (0,1):
                with self.subTest(subtype=subtype,animation=animation):
                    state=dict(source,records=dict(source['records']));data=bytearray.fromhex(state['data']);struct.pack_into('<H',data,0xb6,animation);state['data']=data.hex()
                    if subtype==8:
                        raw=bytearray.fromhex(state['records'][str(handle)]);struct.pack_into('<H',raw,16,9);state['records'][str(handle)]=raw.hex()
                    inputs=dict(selectionIndex=7)
                    if animation:inputs['animationClockCentiseconds']=[0]
                    self.compare(dict(operation='item-use-command',state=state,input=inputs))

    def test_detection_producers_keep_real_merchant_phase_and_skip_animation(self):
        source,handle=self.junk_sale_state(kind=1,subtype=2,shop=0)
        source=step(dict(operation='inventory-transfer',state=source,input=dict(handle=handle,destination='hand')))['state']
        for producer in (1,9):
            with self.subTest(producer=producer):
                state=dict(source,records=dict(source['records']));data=bytearray.fromhex(state['data']);struct.pack_into('<H',data,0xb6,1)
                raw=bytearray.fromhex(state['records'][str(handle)]);struct.pack_into('<5H',raw,12,0x1069,0,producer,0xffff,0xabcd)
                state['data']=data.hex();state['records'][str(handle)]=raw.hex()
                native,_=self.compare(dict(operation='item-use-command',state=state,input=dict(selectionIndex=7)))
                after=bytes.fromhex(native['state']['data']);self.assertEqual(after[0x4eb6],2)
                self.assertEqual(after[0x522:0x530],data[0x522:0x530]);self.assertEqual(after[0x5ae:0x5b2],data[0x5ae:0x5b2])
                self.assertEqual(native['nativeAnimationClockCalls'],0)

    def test_kind5_story_then_detection_preserves_former_unknown_input(self):
        state,unused=self.inventory_transfer_state(1,2)
        made=step(dict(operation='item-factory',state=state,input=dict(kind=5,subtype=10,mode=6,depth=8,attachToBag=True)))
        handle=made['result'];state=step(dict(operation='inventory-transfer',state=made['state'],input=dict(handle=handle,destination='hand')))['state']
        state=dict(state,records=dict(state['records']));raw=bytearray.fromhex(state['records'][str(handle)])
        raw[8]|=0x20;struct.pack_into('<HH',raw,12,0x10a6,7);struct.pack_into('<I',raw,18,0);struct.pack_into('<H',raw,22,0x1069)
        state['records'][str(handle)]=raw.hex()
        self.compare(dict(operation='item-use-command',state=state,input=dict(selectionIndex=7,animationClockCentiseconds=[0])))

    def test_contextual_items_preserve_real_cached_map_objects_trap_rng_and_order(self):
        with gzip.open(ROOT/'analysis/recovery/episode-1-global-cache-arena-regression.json.gz','rt') as stream:source=json.load(stream)['state']
        data=bytearray.fromhex(source['data']);clock=struct.unpack_from('<I',data,0x3cfa)[0];records=dict(source['records'])
        registry=bytes.fromhex(records[str(struct.unpack_from('<H',data,0x4eba)[0])])
        for index in range(struct.unpack_from('<H',registry)[0]):
            actor=struct.unpack_from('<H',registry,4+index*2)[0];raw=bytearray.fromhex(records[str(actor)]);struct.pack_into('<I',raw,14,clock+100000);records[str(actor)]=raw.hex()
        source=dict(source,records=records)
        made=step(dict(operation='item-factory',state=source,input=dict(kind=1,subtype=2,mode=64,depth=3,attachToBag=True)))
        handle=made['result'];original=step(dict(operation='inventory-transfer',state=made['state'],input=dict(handle=handle,destination='hand')))['state']
        template=bytes.fromhex(original['records'][str(handle)])
        cases=(('mixture',[(58,1),(92,0),(95,0)]),('reverse',[(95,0),(92,0),(58,0)]),
               ('scheduled',[(0x8000|58,1),(0x8000|92,0),(0x8000|95,0)]),
               ('counter',[(93,2),(93,65535)]),('scheduled-counter',[(0x805d,65535),(93,1)]),
               ('cooled-bridge',[(0x4069,0),(95,0)]),('allocation-false',[(92,0),(0x8000|95,0),(58,0)]))
        for label,effects in cases:
            with self.subTest(case=label):
                candidate=dict(original,records=dict(original['records']));data=bytearray.fromhex(candidate['data']);struct.pack_into('<H',data,0xb6,1)
                raw=bytearray(template[:12])+bytearray([0x5a]*140);raw[10]=0xe0|len(effects);struct.pack_into('<I',raw,2,0x89abcdef)
                name=candidate['nextHandle'];candidate['records'][str(name)]=b'A contextual item\0'.hex();candidate['nextHandle']=name+2;struct.pack_into('<H',raw,6,name)
                for i,(effect,param) in enumerate(effects):
                    struct.pack_into('<5H',raw,12+i*10,0x1000|effect,40 if effect&0x8000 else 0,param,0x1234,0x5678)
                    if effect&0x4000:struct.pack_into('<I',raw,18+i*10,struct.unpack_from('<I',data,0x3cfa)[0])
                candidate['records'][str(handle)]=raw.hex();candidate['data']=data.hex()
                if label=='allocation-false':candidate=step(dict(operation='queue-effect-insert',state=candidate,input=dict(queue='player',duration=5,type=35,parameter=65535,arg0=0,arg1=0)))['state']
                request=dict(operation='item-use-command',state=candidate,input=dict(selectionIndex=7,animationClockCentiseconds=list(range(0,102400,100))))
                if label=='allocation-false':request['scheduledQueueAllocationOutcomes']=[False,False]
                native,_=self.compare(request)
                if label in ('mixture','reverse'):self.assertGreater(len(native['randomDraws']),0,'Real far traps must exercise native RNG.')
                if label=='scheduled-counter':
                    after=bytes.fromhex(native['state']['data']);self.assertEqual(struct.unpack_from('<H',after,0x4ce6)[0],0,'Direct93 must not insert a second timer.')
                if label in ('scheduled','scheduled-counter'):self.compare(dict(operation='player-expiry',state=native['state'],input=dict(elapsed=10,animationClockCentiseconds=list(range(0,102400,100)))))
        # Preserve the original RevealObjects→Identify input: real map mutation
        # now precedes an actual pending selector, retaining source/cache ownership.
        raw=bytearray(template[:12])+bytearray(20);raw[10]=0x22
        struct.pack_into('<5H',raw,12,0x105c,0,0,0,0);struct.pack_into('<5H',raw,22,0x1069,0,0,0,0)
        candidate=dict(original,records=dict(original['records'],**{str(handle):raw.hex()}))
        self.compare(dict(operation='item-use-selection',state=candidate,input=dict(selectionIndex=7,animationClockCentiseconds=list(range(0,10000,100)))))
        struct.pack_into('<H',raw,26,10);candidate=dict(original,records=dict(original['records'],**{str(handle):raw.hex()}))
        pending=self.managed_step(dict(operation='item-use-selection',state=candidate,input=dict(selectionIndex=7)))
        self.assertIsNone(pending['unsupported'])
        pending_data=bytes.fromhex(pending['state']['data']);before_data=bytes.fromhex(candidate['data'])
        self.assertEqual(struct.unpack_from('<H',pending_data,0x3d66)[0],15)
        self.assertEqual(struct.unpack_from('<H',pending_data,0x4c28)[0],handle)
        self.assertEqual(pending_data[0x3cfa:0x3cfe],before_data[0x3cfa:0x3cfe])
        self.assertEqual(pending['state']['records'],candidate['records'])
        self.assertEqual(pending['state']['levelCaches'],candidate['levelCaches'])
        # Same state and selection, actual whole resource131 INIT and nativeCancel
        # prove ordered map publication, modal return and normal consume/time tail.
        native,_=self.compare(dict(operation='item-use-command',state=candidate,input=dict(selectionIndex=7)))
        self.assertEqual(native['nativeEffectDispatches'],[92,105])
        completed,_=self.compare(dict(operation='item-use-command',state=candidate,
            input=dict(selectionIndex=7,cancelIdentify=True)))
        self.assertNotIn(str(handle),completed['state']['records'])
        # Preserve the earlier105/1 input and the formerly unintegrated105/5
        # property input as positives after the same real RevealObjects callback.
        unknown_raw=bytearray(raw);struct.pack_into('<H',unknown_raw,26,1)
        recovered=dict(candidate,records=dict(candidate['records'],**{str(handle):unknown_raw.hex()}))
        self.compare(dict(operation='item-use-command',state=recovered,input=dict(selectionIndex=7,animationClockCentiseconds=[0])))
        struct.pack_into('<H',unknown_raw,26,5)
        shield=dict(candidate,records=dict(candidate['records'],**{str(handle):unknown_raw.hex()}))
        # The exact old absent-clock request remains an atomic input-contract
        # refusal; it is no longer evidence that native producer5 is unrecovered.
        refused=self.managed_step(dict(operation='item-use-selection',state=shield,input=dict(selectionIndex=7)))
        self.assertIn('explicit DOS clock',refused['unsupported'])
        for field in ('data','records','nextHandle','levelCaches'):self.assertEqual(refused['state'].get(field),shield.get(field))
        self.assertEqual(refused['randomDraws'],[]);self.assertEqual(refused['messages'],[])
        recovered,_=self.compare(dict(operation='item-use-command',state=shield,input=dict(selectionIndex=7,animationClockCentiseconds=[0,100])))
        self.assertEqual(recovered['nativeAnimationClockCalls'],2)
        # Preserve the exact former105/4 input as a whole-command Phase Door positive.
        struct.pack_into('<H',unknown_raw,26,4)
        phase=dict(candidate,records=dict(candidate['records'],**{str(handle):unknown_raw.hex()}))
        self.compare(dict(operation='item-use-command',state=phase,input=dict(selectionIndex=7)))
        # Separate actual105/25 Teleport remains unintegrated in the ordered caller.
        struct.pack_into('<H',unknown_raw,26,25)
        unknown=dict(candidate,records=dict(candidate['records'],**{str(handle):unknown_raw.hex()}))
        refused=self.managed_step(dict(operation='item-use-selection',state=unknown,input=dict(selectionIndex=7)))
        self.assertIn('1080:070a',refused['unsupported'])
        for field in ('data','records','nextHandle','levelCaches'):self.assertEqual(refused['state'].get(field),unknown.get(field))
        self.assertEqual(refused['randomDraws'],[]);self.assertEqual(refused['messages'],[])

    def test_native_zero_type_expiry_remains_valid_scheduler_input(self):
        state=dict(self.traces[0]['before'],records=dict(self.traces[0]['before']['records']))
        data=bytearray.fromhex(state['data']);data[0x4d28]=17
        struct.pack_into('<5H',data,0x4e1e,1,0,0,0,0);state['data']=data.hex()
        native,_=self.compare(dict(operation='turn',state=state,input=dict(elapsed=25,stop=False)))
        self.assertEqual(bytes.fromhex(native['state']['data'])[0x4e1e:0x4e28],data[0x4e1e:0x4e28])
        self.compare(dict(operation='player-expiry',state=native['state'],input=dict(elapsed=1)))

    def test_shared_scalar_items_follow_native_immediate_and_scheduled_callbacks(self):
        for effect,param,arg0,arg1 in ((1,65535,0,0),(1,32768,0,0),(2,2,0,0),(2,32767,0,0),(3,65535,0,0),(10,2,5,0),(12,65535,1,0),(13,0x1234,0x4567,0x89ab),(14,0x100,0x202,3),(25,0,0,0),(26,0,0,0),(56,65535,0,0),(64,2,0,0),(4,1,4,0),(110,1,0,0),(111,1,0,0),(112,1,0,0),(113,1,0,0),(0x3fe,0xabcd,0x1234,0x5678)):
            with self.subTest(effect=effect):
                state,handle=self.inventory_transfer_state(1,2)
                state=step(dict(operation='inventory-transfer',state=state,input=dict(handle=handle,destination='hand')))['state']
                state=dict(state,records=dict(state['records']));data=bytearray.fromhex(state['data']);raw=bytearray.fromhex(state['records'][str(handle)])
                raw=raw[:22]+bytearray([0x5a]*130);raw[10]=0xe1;struct.pack_into('<I',raw,2,0x89abcdef)
                name=state['nextHandle'];state['records'][str(name)]=b'An earned scalar item\0'.hex();state['nextHandle']=name+2;struct.pack_into('<H',raw,6,name)
                struct.pack_into('<5H',raw,12,0x1000|effect,0,param,arg0,arg1)
                if effect in range(110,114):data[0x4cf0+effect-110]=254;data[0x4cf4+effect-110]=253
                state['data']=data.hex();state['records'][str(handle)]=raw.hex()
                self.compare(dict(operation='item-use-command',state=state,input=dict(selectionIndex=7)))

    def test_shared_scalar_scheduled_expiry_and_default_noop_boundaries(self):
        for effect,param,arg0,arg1 in ((1,65535,0,0),(2,2,0,0),(3,65535,0,0),(4,1,4,0),(4,65436,4,0),(5,65535,2,0),(6,1,8,0),(7,1,4,0),(10,2,5,0),(12,65535,1,0),(13,0x1234,0x4567,0x89ab),(14,0x100,0x202,3),(25,0,0,0),(26,0,0,0),(56,65535,0,0),(64,2,0,0),(0,0xffff,0xabcd,0x1234),(0x3fe,0xffff,0xabcd,0x1234),(0x3ff,0xffff,0xabcd,0x1234)):
            with self.subTest(effect=effect):
                state,handle=self.inventory_transfer_state(1,2)
                state=step(dict(operation='inventory-transfer',state=state,input=dict(handle=handle,destination='hand')))['state']
                state=dict(state,records=dict(state['records']));raw=bytearray.fromhex(state['records'][str(handle)])[:22];raw[10]=0x11
                struct.pack_into('<5H',raw,12,0x9000|effect,40,param,arg0,arg1);state['records'][str(handle)]=raw.hex()
                native,_=self.compare(dict(operation='item-use-command',state=state,input=dict(selectionIndex=7)))
                expired,_=self.compare(dict(operation='player-expiry',state=native['state'],input=dict(elapsed=10)))
                if effect==4 and param==65436:self.assertEqual(bytes.fromhex(expired['state']['data'])[0x4eb6],4)

    def test_scheduled_item_producer_success_uses_native_delta_queue(self):
        for current_duration in (0,10,30,40):
            with self.subTest(current_duration=current_duration):
                state,handle=self.inventory_transfer_state(1,18)
                state=step(dict(operation='inventory-transfer',state=state,input=dict(handle=handle,destination='hand')))['state']
                if current_duration:
                    state=step(dict(operation='queue-effect-insert',state=state,input=dict(queue='player',duration=current_duration,type=35,parameter=65535,arg0=0,arg1=0)))['state']
                self.compare(dict(operation='item-use-command',state=state,input=dict(selectionIndex=7)))

    def test_scheduled_item_producer_properties_and_native_failures(self):
        cases=('pure','zero','cooldown','noop102','growth','retry-success','alloc-later-fail','alloc-earlier-fail','realloc-later-fail','realloc-earlier-fail','prior-immediate-fail')
        for case in cases:
            with self.subTest(case=case):
                state,handle=self.inventory_transfer_state(1,18)
                state=step(dict(operation='inventory-transfer',state=state,input=dict(handle=handle,destination='hand')))['state']
                current=40 if case in ('retry-success','alloc-earlier-fail','realloc-earlier-fail') else 10
                if case not in ('pure','zero','cooldown','noop102'):
                    state=step(dict(operation='queue-effect-insert',state=state,input=dict(queue='player',duration=current,type=36,parameter=65535,arg0=0,arg1=0)))['state']
                if case in ('growth','realloc-later-fail','realloc-earlier-fail'):
                    state=step(dict(operation='queue-effect-insert',state=state,input=dict(queue='player',duration=80,type=37,parameter=65535,arg0=0,arg1=0)))['state']
                state=dict(state,records=dict(state['records']))
                data=bytearray.fromhex(state['data']);raw=bytearray.fromhex(state['records'][str(handle)])
                count=1 if case in ('pure','zero') else 3 if case=='prior-immediate-fail' else 2;raw=(raw+bytearray(10))[:12+count*10];raw[10]=(count<<4)|count
                struct.pack_into('<I',raw,2,0xabcdef01)
                struct.pack_into('<5H',raw,12,0x9023,3 if case=='zero' else 123,65534,0x1234,0x5678)
                if count==2:struct.pack_into('<5H',raw,22,0x1023,0,2,0,0)
                if case=='prior-immediate-fail':
                    struct.pack_into('<5H',raw,12,0x1023,0,5,0,0);struct.pack_into('<5H',raw,22,0x9023,120,65535,0,0);struct.pack_into('<5H',raw,32,0x1023,0,2,0,0)
                if case=='cooldown':
                    struct.pack_into('<H',raw,12,0xd023);struct.pack_into('<I',raw,18,struct.unpack_from('<I',data,0x3cfa)[0]-1)
                if case=='noop102':
                    struct.pack_into('<5H',raw,12,0x9066,20,0x1234,0x4567,0x89ab)
                    struct.pack_into('<5H',raw,22,0x1066,0,0xabcd,0xffff,0x1111)
                old_pending=struct.unpack_from('<H',data,0x4ce6)[0]
                old_bytes=state['records'].get(str(old_pending))
                history=[]
                if case in ('retry-success','alloc-later-fail','alloc-earlier-fail','prior-immediate-fail'):
                    for offset in (0x3d2a,0x3d64):
                        h=state['nextHandle'];state['nextHandle']+=2;history.append(h)
                        state['records'][str(h)]=b'old history\0'.hex();struct.pack_into('<H',data,offset,h)
                state['records'][str(handle)]=raw.hex();state['data']=data.hex()
                request=dict(operation='item-use-command',state=state,input=dict(selectionIndex=7))
                if case=='retry-success':request['scheduledQueueAllocationOutcomes']=[False,True]
                if case.startswith('alloc-') or case=='prior-immediate-fail':request['scheduledQueueAllocationOutcomes']=[False,False]
                if case.startswith('realloc-'):request['scheduledQueueAllocationOutcomes']=[False]
                native,_=self.compare(request)
                self.assertNotIn(str(handle),native['state']['records'])
                after=bytes.fromhex(native['state']['data'])
                self.assertGreater(struct.unpack_from('<I',after,0x3cfa)[0],struct.unpack_from('<I',data,0x3cfa)[0])
                for h in history:self.assertNotIn(str(h),native['state']['records'])
                if case.startswith('realloc-'):self.assertEqual(native['state']['records'][str(old_pending)],old_bytes)
                if case=='prior-immediate-fail':self.assertEqual(struct.unpack_from('<H',after,0x4918)[0],(struct.unpack_from('<H',data,0x4918)[0]+5)&65535)
                if case.startswith(('alloc-','realloc-')):self.assertEqual(struct.unpack_from('<H',after,0x4918)[0],struct.unpack_from('<H',data,0x4918)[0])

    def test_scheduled_healing_mixtures_replace_old_refusals(self):
        for words in ((0x1064,0x9023),(0x9023,0x1064)):
            state,handle=self.inventory_transfer_state(1,2)
            state=step(dict(operation='inventory-transfer',state=state,input=dict(handle=handle,destination='hand')))['state']
            state=dict(state,records=dict(state['records']));raw=bytearray.fromhex(state['records'][str(handle)])[:12]+bytearray(20);raw[10]=0x22
            for i,word in enumerate(words):struct.pack_into('<5H',raw,12+i*10,word,120 if word==0x9023 else 0,65535 if word==0x9023 else 20,8,0)
            state['records'][str(handle)]=raw.hex();data=bytearray.fromhex(state['data']);struct.pack_into('<H',data,0x4cfc,1);struct.pack_into('<H',data,0xb6,0);state['data']=data.hex()
            self.compare(dict(operation='item-use-command',state=state,input=dict(selectionIndex=7)))

    def test_ordered_nonmodal_recovery_spell_producers_share_native_callbacks(self):
        source,handle=self.inventory_transfer_state(1,2)
        source=step(dict(operation='inventory-transfer',state=source,input=dict(handle=handle,destination='hand')))['state']
        for producer in (0,14,27,30,12):
            for animation in (0,1):
                with self.subTest(producer=producer,animation=animation):
                    state=dict(source,records=dict(source['records']));data=bytearray.fromhex(state['data'])
                    struct.pack_into('<H',data,0xb6,animation);struct.pack_into('<HH',data,0x4cfc,50,100);struct.pack_into('<H',data,0x4d00,0)
                    item=bytearray.fromhex(state['records'][str(handle)])[:12]+bytearray([0xa7]*140)
                    item[10]=0xe2;item[9]|=1;struct.pack_into('<I',item,2,0x89abcdef)
                    name=state['nextHandle'];state['nextHandle']+=2;state['records'][str(name)]=b'Ordinary recovery producer\0'.hex();struct.pack_into('<H',item,6,name)
                    struct.pack_into('<5H',item,12,0x1069,0,producer,0xffff,0x8765)
                    struct.pack_into('<5H',item,22,0x1003,0,2,0x4321,0x89ab)
                    state['records'][str(handle)]=item.hex();state['data']=data.hex()
                    native,_=self.compare(dict(operation='item-use-command',state=state,input=dict(selectionIndex=7,animationClockCentiseconds=list(range(0,10000,10)))))
                    after=bytes.fromhex(native['state']['data'])
                    self.assertEqual(after[0x4d00:0x4d02],data[0x4d00:0x4d02])
                    self.assertNotIn(str(handle),native['state']['records'])
                    self.assertEqual(native['nativeAnimationClockCalls'],11 if animation else 0)

    def test_recovery_spell_producer_arithmetic_cure_and_merchant_boundaries(self):
        source,handle=self.inventory_transfer_state(1,2)
        source=step(dict(operation='inventory-transfer',state=source,input=dict(handle=handle,destination='hand')))['state']
        cases=[(p,h,m) for p in (0,14,27,30) for h,m in ((1,100),(65535,100),(30000,32767))]+[(12,50,100)]
        for producer,health,maximum in cases:
            with self.subTest(producer=producer,health=health,maximum=maximum):
                state=dict(source,records=dict(source['records']));data=bytearray.fromhex(state['data'])
                struct.pack_into('<H',data,0xb6,0);struct.pack_into('<HH',data,0x4cfc,health,maximum)
                item=bytearray.fromhex(state['records'][str(handle)]);item[10]=(item[10]&0xf0)|1
                struct.pack_into('<5H',item,12,0x1069,0,producer,0xffff,0xffff)
                state['records'][str(handle)]=item.hex()
                if producer==12:
                    for pointer in (0x504,0x506):
                        queue=state['nextHandle'];state['nextHandle']+=2;struct.pack_into('<H',data,pointer,queue)
                        entries=[(10,32,3,0,0),(20,32,5,0,0)]
                        state['records'][str(queue)]=(struct.pack('<HH',2,2)+b''.join(struct.pack('<5H',*entry) for entry in entries)).hex()
                state['data']=data.hex()
                native,_=self.compare(dict(operation='item-use-command',state=state,input=dict(selectionIndex=7)))
                if producer==12:self.assertEqual(bytes.fromhex(native['state']['data'])[0x504:0x508],bytes(4))
        shop,handle=self.junk_sale_state(kind=1,subtype=2,shop=0)
        shop=step(dict(operation='inventory-transfer',state=shop,input=dict(handle=handle,destination='hand')))['state']
        for producer in (0,14,27,30,12):
            with self.subTest(shopProducer=producer):
                state=dict(shop,records=dict(shop['records']));data=bytearray.fromhex(state['data']);struct.pack_into('<H',data,0xb6,1)
                struct.pack_into('<H',data,0x4d00,0);item=bytearray.fromhex(state['records'][str(handle)]);item[10]=(item[10]&0xf0)|1
                struct.pack_into('<5H',item,12,0x1069,0,producer,0xffff,0xabcd);state['records'][str(handle)]=item.hex();state['data']=data.hex()
                native,_=self.compare(dict(operation='item-use-command',state=state,input=dict(selectionIndex=7)))
                after=bytes.fromhex(native['state']['data'])
                self.assertEqual(after[0x4eb6],2);self.assertEqual(after[0x522:0x530],data[0x522:0x530])
                self.assertEqual(after[0x5ae:0x5b2],data[0x5ae:0x5b2]);self.assertEqual(after[0x4d00:0x4d02],data[0x4d00:0x4d02])
                self.assertEqual(native['nativeAnimationClockCalls'],0)

    def test_nonmodal_recovery_producer_mixtures_keep_native_order(self):
        source,handle=self.inventory_transfer_state(1,2)
        source=step(dict(operation='inventory-transfer',state=source,input=dict(handle=handle,destination='hand')))['state']
        for label,effects in (
                ('two-heals',[(0x1069,0,0),(0x1069,30,0)]),
                ('target-heal',[(0x1069,3,0),(0x1069,27,0)]),
                ('heal-cure',[(0x1069,14,0),(0x1069,12,0)]),
                ('skipped-identify',[(0x1069,0,0),(0x5069,10,0)]),
                ('scheduled-false',[(0x1069,0,0),(0x9023,65535,8),(0x1069,30,0)])):
            with self.subTest(label=label):
                state=dict(source,records=dict(source['records']))
                if label=='scheduled-false':state=step(dict(operation='queue-effect-insert',state=state,input=dict(queue='player',duration=10,type=35,parameter=1,arg0=0,arg1=0)))['state']
                data=bytearray.fromhex(state['data']);struct.pack_into('<H',data,0xb6,1);struct.pack_into('<HH',data,0x4cfc,50,100)
                item=bytearray.fromhex(state['records'][str(handle)])[:12]+bytearray(10*len(effects));item[10]=len(effects)*17
                for i,(word,param,duration) in enumerate(effects):
                    struct.pack_into('<5H',item,12+i*10,word,duration,param,0xffff,0x1234)
                    if word&0x4000:struct.pack_into('<I',item,18+i*10,struct.unpack_from('<I',data,0x3cfa)[0])
                state['records']=dict(state['records'],**{str(handle):item.hex()});state['data']=data.hex()
                inputs=dict(selectionIndex=7,animationClockCentiseconds=list(range(0,10000,10)))
                if label=='target-heal':inputs['cancel']=True
                request=dict(operation='item-use-command',state=state,input=inputs)
                if label=='scheduled-false':request['scheduledQueueAllocationOutcomes']=[False,False]
                native,_=self.compare(request)
                self.assertEqual(native['nativeAnimationClockCalls'],22 if label in ('two-heals','heal-cure') else 11)

    def test_healing_animation_uses_full_second_and_midnight_clock_samples(self):
        state,handle=self.inventory_transfer_state(1,2)
        state=step(dict(operation='inventory-transfer',state=state,input=dict(handle=handle,destination='hand')))['state']
        state=dict(state,records=dict(state['records']))
        data=bytearray.fromhex(state['data']);struct.pack_into('<H',data,0xb6,1);struct.pack_into('<HH',data,0x4cfc,50,100)
        state['data']=data.hex();raw=bytearray.fromhex(state['records'][str(handle)])
        raw[10]=(raw[10]&0xf0)|1;struct.pack_into('<5H',raw,12,0x1064,0,7,3,0)
        state['records'][str(handle)]=raw.hex()
        for start in (0,8_639_950):
            with self.subTest(start=start):
                samples=[(start+offset)%8_640_000 for offset in range(0,110,10)]
                native,managed=self.compare(dict(operation='item-use-command',state=state,
                    input=dict(selectionIndex=7,animationClockCentiseconds=samples)))
                self.assertEqual(native['nativeAnimationClockCalls'],11)
                self.assertEqual(native['randomDraws'][:3000],managed['randomDraws'][:3000])
                self.assertGreaterEqual(len(native['randomDraws']),3000)

    def test_shield_animation_uses_full_second_subsecond_and_midnight(self):
        for start in (0,8_639_950):
            state=dict(self.traces[0]['before'],records=dict(self.traces[0]['before']['records']))
            data=bytearray.fromhex(state['data']);struct.pack_into('<H',data,0xb6,1);data[0x4eb6]=1
            struct.pack_into('<5H',data,0x4de0,1,105,5,0,0)
            struct.pack_into('<H',data,0x4e1e,0);struct.pack_into('<H',data,0x4ce6,0);state['data']=data.hex()
            samples=[(start+offset)%8_640_000 for offset in range(0,110,10)]
            with self.subTest(start=start):
                native,_=self.compare(dict(state=state,input=dict(elapsed=600,stop=False,animationClockCentiseconds=samples)))
                self.assertEqual(native['nativeAnimationClockCalls'],11)
                self.assertEqual(native['nativeAnimationPixelCalls'],0)
                self.assertGreaterEqual(len(native['randomDraws']),2000)

    def test_rendered_item_animation_preserves_descriptor_and_target_order(self):
        source,handle=self.inventory_transfer_state(1,2)
        source=step(dict(operation='inventory-transfer',state=source,input=dict(handle=handle,destination='hand')))['state']
        for effects in ((105,100),(100,105),(100,100)):
            for cancel in ((False,True) if 105 in effects else (False,)):
                with self.subTest(effects=effects,cancel=cancel):
                    state=dict(source,records=dict(source['records']));data=bytearray.fromhex(state['data'])
                    struct.pack_into('<H',data,0xb6,1);struct.pack_into('<HH',data,0x4cfc,50,100);state['data']=data.hex()
                    item=bytearray.fromhex(state['records'][str(handle)])[:12]+bytearray(20);item[10]=0x22
                    for i,effect in enumerate(effects):struct.pack_into('<5H',item,12+i*10,0x1000|effect,0,3 if effect==105 else 7,3,0)
                    state['records'][str(handle)]=item.hex()
                    inputs=dict(selectionIndex=7,animationClockCentiseconds=list(range(0,10000,10)))
                    if cancel:inputs['cancel']=True
                    native,managed=self.compare(dict(operation='item-use-command',state=state,input=inputs))
                    self.assertEqual(native['oracleContract']['wholeInitialCommand'],True)
                    if cancel:self.assertEqual(native['oracleContract']['wholeTargetLifecycle'],False)
                    self.assertEqual(native['nativeAnimationClockCalls'],22 if effects==(100,100) else 11)

    def test_ordered_item_rune_producer_uses_live_queue_and_caller_tail(self):
        cases=(('rune-only',[(126,0)],{}),('rune-scalar',[(126,0),(101,0)],{}),
            ('twice',[(126,0),(126,0)],{}),('learn-rune',[(104,17),(126,0)],{}),
            ('rune-heal',[(126,0),(100,20)],dict(animationClockCentiseconds=[0,100])),
            ('target-rune',[(105,3),(126,0)],dict(cancel=True)),
            ('identify-rune',[(105,10),(126,0)],dict(identifySelections=[None])),
            ('cooldown-equal',[(0x407e,0),(101,0)],{}),('cooldown-expired',[(0x407e,0),(101,0)],{}))
        for kind,subtype in ((1,2),(2,20)):
            source,handle=self.inventory_transfer_state(kind,subtype)
            source=step(dict(operation='inventory-transfer',state=source,input=dict(handle=handle,destination='hand')))['state']
            for label,effects,extra in cases:
                with self.subTest(kind=kind,case=label):
                    state=dict(source,records=dict(source['records']));data=bytearray.fromhex(state['data'])
                    struct.pack_into('<H',data,0xb6,int(label=='rune-heal'));struct.pack_into('<HH',data,0x4cfc,20,100)
                    raw=bytearray.fromhex(state['records'][str(handle)])[:12]+bytearray([0x5a]*40);raw[10]=0x40|len(effects)
                    raw[8]=0x44 if label=='twice' else 0x54;struct.pack_into('<I',raw,2,0x76543210)
                    name=state['nextHandle'];state['nextHandle']+=2;state['records'][str(name)]=b'Uncatalogued rune item\0'.hex();struct.pack_into('<H',raw,6,name)
                    now=struct.unpack_from('<I',data,0x3cfa)[0]
                    for i,(effect,parameter) in enumerate(effects):
                        struct.pack_into('<5H',raw,12+i*10,0x1000|effect,8,parameter,0x9876 if effect in (126,0x407e) else 0,0xabcd if effect in (126,0x407e) else 0)
                        if effect==0x407e:struct.pack_into('<I',raw,18+i*10,now if label=='cooldown-equal' else now-1)
                    state['data']=data.hex();state['records'][str(handle)]=raw.hex()
                    native,_=self.compare(dict(operation='item-use-command',state=state,input=dict(selectionIndex=7,**extra)))
                    self.assertTrue(native['oracleContract']['wholeInitialCommand'])
                    self.assertEqual(str(handle) in native['state']['records'],label=='twice')
                    if label=='cooldown-equal':self.assertEqual(native['randomDraws'],[])
                    else:self.assertTrue(any(draw['bound']==2 for draw in native['randomDraws']))

    def test_ordered_item_learning_uses_native_properties_and_caller_tail(self):
        cases=[(index,'new') for index in (0,17,31,32,35,0xffff)] + [(0,'known'),(0,'full'),(0xffff,'exhausted')]
        for kind,subtype in ((1,2),(2,1)):
            source,handle=self.inventory_transfer_state(kind,subtype)
            source=step(dict(operation='inventory-transfer',state=source,input=dict(handle=handle,destination='hand')))['state']
            for parameter,variant in cases:
                with self.subTest(kind=kind,parameter=parameter,variant=variant):
                    state=dict(source,records=dict(source['records']));data=bytearray.fromhex(state['data'])
                    struct.pack_into('<H',data,0xb6,0);struct.pack_into('<10h',data,0x81c,*([-1]*10));struct.pack_into('<H',data,0x81a,0)
                    for spell in range(36):data[0x63a+spell*12+4]=2 if variant=='exhausted' else 0xff
                    if variant=='known':data[0x63a+parameter*12+4]=2
                    if variant=='full':struct.pack_into('<10h',data,0x81c,*range(10));struct.pack_into('<H',data,0x81a,10)
                    raw=bytearray.fromhex(state['records'][str(handle)])[:12]+bytearray([0x5a]*40);raw[10]=0x42
                    raw[8]=0x44 if variant=='known' else 0x54
                    struct.pack_into('<I',raw,2,0x89abcdef)
                    name=state['nextHandle'];state['nextHandle']+=2;state['records'][str(name)]=b'Uncatalogued learning item\0'.hex();struct.pack_into('<H',raw,6,name)
                    struct.pack_into('<5H',raw,12,0x1068,0,parameter,0x9876,0xabcd)
                    struct.pack_into('<5H',raw,22,0x1065,0,0x1234,0x5678,0x9abc)
                    state['data']=data.hex();state['records'][str(handle)]=raw.hex()
                    native,managed=self.compare(dict(operation='item-use-command',state=state,input=dict(selectionIndex=7)))
                    after=bytes.fromhex(native['state']['data']);selected=0 if parameter==0xffff else parameter
                    if variant not in ('known','exhausted'):self.assertNotEqual(after[0x63a+selected*12+4],0xff)
                    self.assertEqual(str(handle) in native['state']['records'],variant=='known')
                    self.assertEqual(native['randomDraws'],[])
                    self.assertEqual(struct.unpack_from('<I',after,0x3cfa)[0]-struct.unpack_from('<I',data,0x3cfa)[0],100)
                    self.assertTrue(native['oracleContract']['wholeInitialCommand'])

    def test_ordered_item_learning_cooldown_and_composed_returns(self):
        cases=(('twice',[(104,17),(104,17)],{}),('scalar-first',[(101,0),(104,17)],{}),
            ('healing-first',[(100,20),(104,17)],dict(animationClockCentiseconds=[0,100])),
            ('target-first',[(105,3),(104,17)],dict(cancel=True)),
            ('identify-first',[(105,10),(104,17)],dict(identifySelections=[None])),
            ('identify-last',[(104,17),(105,10)],dict(identifySelections=[None])),
            ('cooldown-equal',[(0x4068,17),(101,0)],{}),('cooldown-expired',[(0x4068,17),(101,0)],{}),
            ('inactive',[(0x0068,17),(101,0)],{}))
        for label,effects,extra in cases:
            with self.subTest(case=label):
                state,handle=self.inventory_transfer_state(2,1)
                state=step(dict(operation='inventory-transfer',state=state,input=dict(handle=handle,destination='hand')))['state']
                state=dict(state,records=dict(state['records']));data=bytearray.fromhex(state['data'])
                struct.pack_into('<H',data,0xb6,int(label=='healing-first'));struct.pack_into('<HH',data,0x4cfc,20,100)
                data[0x63a+17*12+4]=255;struct.pack_into('<10h',data,0x81c,*([-1]*10));struct.pack_into('<H',data,0x81a,0)
                raw=bytearray.fromhex(state['records'][str(handle)])[:12]+bytearray(10*len(effects));raw[10]=len(effects)*17
                now=struct.unpack_from('<I',data,0x3cfa)[0]
                for i,(effect,parameter) in enumerate(effects):
                    word=effect if label=='inactive' and i==0 else 0x1000|effect
                    struct.pack_into('<5H',raw,12+i*10,word,8,parameter,0x9876 if effect==104 else 0,0xabcd if effect==104 else 0)
                    if effect==0x4068:struct.pack_into('<I',raw,18+i*10,now if label=='cooldown-equal' else now-1)
                state['data']=data.hex();state['records'][str(handle)]=raw.hex()
                native,_=self.compare(dict(operation='item-use-command',state=state,input=dict(selectionIndex=7,**extra)))
                learned=bytes.fromhex(native['state']['data'])[0x63a+17*12+4]!=255
                self.assertEqual(learned,label not in ('cooldown-equal','inactive'))
        # Actual original belt owner/slot, not a fabricated bag-use command.
        state,handle=self.inventory_transfer_state(1,2,with_belt=True)
        state=step(dict(operation='inventory-transfer',state=state,input=dict(handle=handle,destination='belt',slot=0)))['state']
        state=dict(state,records=dict(state['records']));raw=bytearray.fromhex(state['records'][str(handle)])
        struct.pack_into('<5H',raw,12,0x1068,0,17,0xffff,0xffff);state['records'][str(handle)]=raw.hex()
        data=bytearray.fromhex(state['data']);struct.pack_into('<H',data,0xb6,0);data[0x63a+17*12+4]=255;state['data']=data.hex()
        self.compare(dict(operation='item-use-command',state=state,input=dict(selectionIndex=15)))

    def test_property_consumable_ordered_healing_ignores_factory_profile(self):
        source=dict(self.traces[0]['before'],records=dict(self.traces[0]['before']['records']))
        data=bytearray.fromhex(source['data']);struct.pack_into('<H',data,0x5ae,65535);struct.pack_into('<H',data,0xb6,0);source['data']=data.hex()
        for kind,subtype,animation in ((1,2,0),(2,5,0),(1,2,1),(2,5,1),(1,2,2)):
            made=step(dict(operation='item-factory',state=source,input=dict(kind=kind,subtype=subtype,mode=6,depth=8,attachToBag=True)))
            handle=made['result'];held=step(dict(operation='inventory-transfer',state=made['state'],input=dict(handle=handle,destination='hand')))['state']
            state=dict(held,records=dict(held['records']))
            item=bytearray.fromhex(state['records'][str(handle)])[:12]+bytearray(20)
            item[10]=0x22;struct.pack_into('<I',item,2,0xabcdef01)
            data=bytearray.fromhex(state['data']);struct.pack_into('<H',data,0xb6,animation if animation<2 else 0);struct.pack_into('<HH',data,0x4cfc,1,100)
            if animation==2:struct.pack_into('<H',data,0x32a,1);state['data']=data.hex()
            struct.pack_into('<5H',item,12,0x1064,0,7,3,0)
            struct.pack_into('<5H',item,22,0x1064,0,11,4,0)
            state['records'][str(handle)]=item.hex()
            self.compare(dict(operation='item-use-command',state=state,input=dict(selectionIndex=7,animationClockCentiseconds=list(range(0,102400,100)))))

    def test_property_consumable_synchronous_effect_mixtures(self):
        source=dict(self.traces[0]['before'],records=dict(self.traces[0]['before']['records']))
        data=bytearray.fromhex(source['data']);struct.pack_into('<H',data,0x5ae,65535);struct.pack_into('<HHHH',data,0x4cfc,50,100,0,100);source['data']=data.hex()
        effects=((114,7,3),(114,100,3),(114,20,7),(120,1,0),(101,0,0),(4,1,4),(35,1,0),(115,0,0))
        for effect,arg0,arg1 in effects:
            for animation in (0,1):
                with self.subTest(effect=effect,animation=animation):
                    made=step(dict(operation='item-factory',state=source,input=dict(kind=1,subtype=2,mode=6,depth=8,attachToBag=True)))
                    handle=made['result'];held=step(dict(operation='inventory-transfer',state=made['state'],input=dict(handle=handle,destination='hand')))['state']
                    state=dict(held,records=dict(held['records']))
                    item=bytearray.fromhex(state['records'][str(handle)])[:12]+bytearray(20);item[10]=0x22
                    struct.pack_into('<I',item,2,0xfedcba98)
                    struct.pack_into('<5H',item,12,0x1000|effect,0,arg0,arg1,0)
                    struct.pack_into('<5H',item,22,0x1064,0,11,4,0)
                    state['records'][str(handle)]=item.hex()
                    data=bytearray.fromhex(state['data']);struct.pack_into('<H',data,0xb6,animation)
                    if effect==114 and arg0==100:struct.pack_into('<HH',data,0x4d00,0,1000)
                    if effect==114 and arg0==20:struct.pack_into('<HH',data,0x4d00,0xffff,100)
                    state['data']=data.hex()
                    self.compare(dict(operation='item-use-command',state=state,input=dict(selectionIndex=7,animationClockCentiseconds=list(range(0,102400,100)))))

    def test_property_consumable_layout_cooldown_and_retention(self):
        source=dict(self.traces[0]['before'],records=dict(self.traces[0]['before']['records']))
        data=bytearray.fromhex(source['data']);struct.pack_into('<H',data,0x5ae,65535);struct.pack_into('<H',data,0xb6,0);struct.pack_into('<HHHH',data,0x4cfc,50,100,0,100);source['data']=data.hex()
        for capacity in (2,14,15):
            for consumed in (False,True):
                for first in (('inactive','equal-unknown','past-heal','equal-only','inactive-only') if capacity==2 and not consumed else ('inactive','equal-unknown','past-heal')):
                    with self.subTest(capacity=capacity,consumed=consumed,first=first):
                        made=step(dict(operation='item-factory',state=source,input=dict(kind=1,subtype=2,mode=6,depth=8,attachToBag=True)))
                        handle=made['result'];held=step(dict(operation='inventory-transfer',state=made['state'],input=dict(handle=handle,destination='hand')))['state']
                        state=dict(held,records=dict(held['records']))
                        item=bytearray.fromhex(state['records'][str(handle)])[:12]+bytearray([0xa7]*(capacity*10))
                        item[10]=capacity*16+2;item[8]=0x54 if consumed else 0x44;item[9]|=1
                        struct.pack_into('<I',item,2,0x13579bdf)
                        name=state['nextHandle'];state['nextHandle']+=2;state['records'][str(name)]=b'Custom restorative\0'.hex();struct.pack_into('<H',item,6,name)
                        now=struct.unpack_from('<I',bytes.fromhex(state['data']),0x3cfa)[0]
                        struct.pack_into('<5H',item,12,0x03fe,0,0,0,0)
                        if first not in ('inactive','inactive-only'):
                            struct.pack_into('<5H',item,12,0x53fe if first in ('equal-unknown','equal-only') else 0x5064,8,7,0,0)
                            struct.pack_into('<I',item,18,now if first in ('equal-unknown','equal-only') else now-1)
                        struct.pack_into('<5H',item,22,0 if first in ('equal-only','inactive-only') else 0x1064,0,11,4,0)
                        state['records'][str(handle)]=item.hex()
                        self.compare(dict(operation='item-use-command',state=state,input=dict(selectionIndex=7)))

    def test_reserved_charged_property_descriptors_match_native(self):
        protocol=json.loads((ROOT/'analysis/recovery/episode-1-charged-ordered-protocol.json').read_text())
        for case in protocol['heldOutCases']:
            with self.subTest(case=case['id']):
                source=json.loads(json.dumps(self.traces[5]['before']))
                made=step(dict(operation='item-factory',state=source,input=dict(kind=case['kind'],subtype=case['subtype'],mode=64,depth=3,attachToBag=True)))
                handle=made['result']
                state=step(dict(operation='inventory-transfer',state=made['state'],input=dict(handle=handle,destination='hand')))['state']
                count=case['count'];item=bytearray.fromhex(state['records'][str(handle)])[:12]+bytearray(max(10,count*10))
                item[8]=case['flags8'];item[9]=case['flags9'];item[10]=(count<<4)|count
                struct.pack_into('<I',item,2,case['value']);struct.pack_into('<H',item,14,case['packedCharge'])
                for index in range(1,count):struct.pack_into('<5H',item,12+index*10,0x1000,0,0,0,0)
                if count>1:struct.pack_into('<5H',item,12+(count-1)*10,0x1064,0,20,8,0)
                state['records'][str(handle)]=item.hex()
                self.compare(dict(operation='item-use-command',state=state,input=dict(selectionIndex=7,animationClockCentiseconds=list(range(0,102400,100)))))

    def test_charged_original_callbacks_with_animation_modes(self):
        for kind,subtype in ((3,3),(3,4),(3,5),(4,1),(4,5),(4,6)):
            original,handle=self.inventory_transfer_state(kind,subtype)
            original=step(dict(operation='inventory-transfer',state=original,input=dict(handle=handle,destination='hand')))['state']
            for animation in (0,1):
                with self.subTest(kind=kind,subtype=subtype,animation=animation):
                    state=json.loads(json.dumps(original));data=bytearray.fromhex(state['data']);struct.pack_into('<H',data,0xb6,animation)
                    struct.pack_into('<HH',data,0x4cfc,40,100);state['data']=data.hex()
                    self.compare(dict(operation='item-use-command',state=state,input=dict(selectionIndex=7,animationClockCentiseconds=list(range(0,102400,100)))))

    def test_compound_charged_item_live_descriptors_match_native(self):
        for kind,subtype in ((3,1),(4,1)):
            original,handle=self.inventory_transfer_state(kind,subtype)
            original=step(dict(operation='inventory-transfer',state=original,input=dict(handle=handle,destination='hand')))['state']
            for count in (1,3,15):
                for consumed in (False,True):
                    with self.subTest(kind=kind,count=count,consumed=consumed):
                        state=json.loads(json.dumps(original));data=bytearray.fromhex(state['data']);struct.pack_into('<H',data,0xb6,0);struct.pack_into('<HH',data,0x4cfc,40,100)
                        capacity=max(count,4);item=bytearray.fromhex(state['records'][str(handle)])[:12]+bytearray([0xa5]*(capacity*10))
                        item[8]=0x74 if consumed else 0x64;item[9]=3;item[10]=(capacity<<4)|count;struct.pack_into('<I',item,2,1)
                        for index in range(count):struct.pack_into('<5H',item,12+index*10,0 if index==0 else 0x1000,15 if index==0 else 0,0,0,0)
                        if count>1:struct.pack_into('<5H',item,12+(count-1)*10,0x1064,0,20,8,0)
                        state['data']=data.hex();state['records'][str(handle)]=item.hex()
                        native,_=self.compare(dict(operation='item-use-command',state=state,input=dict(selectionIndex=7)))
                        self.assertEqual(str(handle) not in native['state']['records'],consumed)

    def test_charged_ordered_animation_options_match_actual_native(self):
        for kind,subtype in ((3,3),(3,4),(3,5),(4,1),(4,5),(4,6)):
            original,handle=self.inventory_transfer_state(kind,subtype)
            original=step(dict(operation='inventory-transfer',state=original,input=dict(handle=handle,destination='hand')))['state']
            for enabled in (0,1):
                with self.subTest(kind=kind,subtype=subtype,animation=enabled):
                    state=json.loads(json.dumps(original));data=bytearray.fromhex(state['data'])
                    struct.pack_into('<H',data,0xb6,enabled);struct.pack_into('<HH',data,0x4cfc,10,100);state['data']=data.hex()
                    self.compare(dict(operation='item-use-command',state=state,paintContext=dict(clientRect=[0,0,2048,2048],dirtyRects=[]),input=dict(selectionIndex=7,animationClockCentiseconds=list(range(0,102400,100)))))

    def test_compound_charged_source_selector_sees_debit_and_resumes_live(self):
        for kind in (3,4):
            original,handle,template=self.ordered_identify_state(kind,1)
            for choice in ('pending','cancel','source'):
                with self.subTest(kind=kind,choice=choice):
                    state=json.loads(json.dumps(original));raw=bytearray(template[:12])+bytearray(30)
                    raw[8]=0x64;raw[9]=2;raw[10]=0x33
                    struct.pack_into('<5H',raw,12,0,11,0,0,0)
                    struct.pack_into('<5H',raw,22,0x1069,0,10,0,0)
                    struct.pack_into('<5H',raw,32,0x1064,0,20,8,0)
                    state['records'][str(handle)]=raw.hex();inputs=dict(selectionIndex=7)
                    if choice=='cancel':inputs['cancelIdentify']=True
                    elif choice=='source':inputs['identifyIndex']=0
                    native,_=self.compare(dict(operation='item-use-command',state=state,input=inputs))
                    after=bytes.fromhex(native['state']['records'][str(handle)])
                    self.assertEqual(struct.unpack_from('<H',after,14)[0],7)
                    if choice=='pending':
                        self.assertEqual(bytes.fromhex(native['state']['data'])[0x3cfa:0x3cfe],bytes.fromhex(state['data'])[0x3cfa:0x3cfe])
                        self.assertEqual(struct.unpack_from('<H',bytes.fromhex(native['state']['data']),0x4c28)[0],handle)
                    if choice=='source':self.assertEqual(after[9]&1,1)

    def test_compound_charged_missing_later_operation_restores_charge_value_and_state(self):
        for earlier in (0x1064,0x107e):
            state,handle=self.inventory_transfer_state(3,1)
            state=step(dict(operation='inventory-transfer',state=state,input=dict(handle=handle,destination='hand')))['state']
            data=bytearray.fromhex(state['data']);struct.pack_into('<H',data,0xb6,0);struct.pack_into('<HH',data,0x4cfc,10,100)
            raw=bytearray.fromhex(state['records'][str(handle)])[:12]+bytearray(30);raw[8]=0x64;raw[10]=0x33
            struct.pack_into('<5H',raw,12,0,8,0,0,0);struct.pack_into('<5H',raw,22,earlier,0,20,8,0);struct.pack_into('<5H',raw,32,0x1069,0,25,0,0)
            state=dict(state,data=data.hex(),records=dict(state['records'],**{str(handle):raw.hex()}))
            refused=self.managed_step(dict(operation='item-use-command',state=state,input=dict(selectionIndex=7)))
            self.assertIn('producer25',refused['unsupported'])
            for field in ('data','records','nextHandle'):self.assertEqual(refused['state'][field],state[field],field)
            # Absent versus explicitly empty cache arenas encode the same driver state.
            empty=dict(memory={},disk={})
            self.assertEqual(refused['state'].get('levelCaches') or empty,state.get('levelCaches') or empty)
            self.assertEqual(refused['randomDraws'],[]);self.assertEqual(refused['messages'],[]);self.assertEqual(refused['evidenceReads'],[])

    def test_charged_descriptors_use_producer_properties_not_factory_subtype(self):
        for kind in (3,4):
            original,handle=self.inventory_transfer_state(kind,1)
            original=step(dict(operation='inventory-transfer',state=original,input=dict(handle=handle,destination='hand')))['state']
            for producer in (0,4,5,12,18,19,20,21,22):
                with self.subTest(kind=kind,producer=producer):
                    state=json.loads(json.dumps(original));data=bytearray.fromhex(state['data']);struct.pack_into('<H',data,0xb6,0);struct.pack_into('<HH',data,0x4cfc,10,100)
                    raw=bytearray.fromhex(state['records'][str(handle)]);struct.pack_into('<5H',raw,22,0x1069,0,producer,0,0)
                    state['data']=data.hex();state['records'][str(handle)]=raw.hex()
                    self.compare(dict(operation='item-use-command',state=state,input=dict(selectionIndex=7)))

    def test_charged_header_bits_and_empty_layout_follow_native(self):
        for kind,subtype in ((3,2),(4,1)):
            original,handle=self.inventory_transfer_state(kind,subtype)
            original=step(dict(operation='inventory-transfer',state=original,input=dict(handle=handle,destination='hand')))['state']
            for flags in (0x40,0x44,0x60,0x64,0x24,0x74,0x70):
                for count,packed in ((0,0),(1,3),(3,4),(15,0xfffc)):
                    with self.subTest(kind=kind,flags=flags,count=count,packed=packed):
                        state=json.loads(json.dumps(original));data=bytearray.fromhex(state['data']);struct.pack_into('<H',data,0xb6,0)
                        item=bytearray.fromhex(state['records'][str(handle)])[:12]+bytearray(max(10,count*10))
                        item[8]=flags;item[9]=3 if flags&4 else 2;item[10]=(count<<4)|count;struct.pack_into('<I',item,2,0xffffffff);struct.pack_into('<H',item,14,packed)
                        for index in range(1,count):struct.pack_into('<5H',item,12+index*10,0x1000,0,0,0,0)
                        state['data']=data.hex();state['records'][str(handle)]=item.hex()
                        self.compare(dict(operation='item-use-command',state=state,input=dict(selectionIndex=7)))

    def test_compound_charged_cooldowns_and_scheduled_callbacks_match_native(self):
        original,handle=self.inventory_transfer_state(3,1)
        original=step(dict(operation='inventory-transfer',state=original,input=dict(handle=handle,destination='hand')))['state']
        for scheduled in (False,True):
            for duration in (0,1,7,100):
                with self.subTest(scheduled=scheduled,duration=duration):
                    state=json.loads(json.dumps(original));data=bytearray.fromhex(state['data']);struct.pack_into('<H',data,0xb6,0);struct.pack_into('<HH',data,0x4cfc,10,100)
                    raw=bytearray.fromhex(state['records'][str(handle)])[:12]+bytearray(30);raw[8]=0x64;raw[10]=0x33
                    struct.pack_into('<5H',raw,12,0,11,0,0,0)
                    if scheduled:struct.pack_into('<5H',raw,22,0x9023,duration*4,65535,0,0)
                    else:
                        now=struct.unpack_from('<I',data,0x3cfa)[0]
                        struct.pack_into('<5H',raw,22,0x5064,8,20,0,0);struct.pack_into('<I',raw,28,now+(duration-1))
                    struct.pack_into('<5H',raw,32,0x1064,0,20,8,0)
                    state['data']=data.hex();state['records'][str(handle)]=raw.hex()
                    request=dict(operation='item-use-command',state=state,input=dict(selectionIndex=7))
                    if not scheduled and duration>1:
                        # Retain these inputs as expected native menu refusals, not route failures.
                        with self.assertRaisesRegex(ValueError,'disables this selection'):step(request)
                        self.managed.stdin.write(json.dumps(request)+'\n');self.managed.stdin.flush()
                        refused=json.loads(self.managed.stdout.readline());self.assertIn('disabled',refused['error'])
                        # The declared bag component separately exercises1522's cooldown skip arm.
                        component=step(dict(operation='inventory-transfer',state=state,input=dict(handle=handle,destination='bag')))['state']
                        component_data=bytes.fromhex(component['data']);record=bytearray.fromhex(component['records'][str(handle)])
                        struct.pack_into('<I',record,28,struct.unpack_from('<I',component_data,0x3cfa)[0]+duration-1)
                        component['records'][str(handle)]=record.hex()
                        self.compare(dict(operation='item-use',state=component,input=dict(handle=handle)))
                    else:self.compare(request)

    def test_charged_summon_uses_actual_descriptor_selector_arguments(self):
        original,handle=self.inventory_transfer_state(3,7)
        original=step(dict(operation='inventory-transfer',state=original,input=dict(handle=handle,destination='hand')))['state']
        data=bytes.fromhex(original['data']);registry=struct.unpack_from('<H',data,0x4eba)[0]
        actor=struct.unpack_from('<H',bytes.fromhex(original['records'][str(registry)]),4)[0]
        creature=bytes.fromhex(original['records'][str(actor)])
        for effect,group,species in ((124,65535,65535),(124,creature[0],creature[1]),(125,creature[0],creature[1])):
            with self.subTest(effect=effect,group=group,species=species):
                state=json.loads(json.dumps(original));data=bytearray.fromhex(state['data']);struct.pack_into('<H',data,0xb6,0)
                raw=bytearray.fromhex(state['records'][str(handle)]);struct.pack_into('<5H',raw,22,0x1000|effect,0,group,species,1234)
                state['data']=data.hex();state['records'][str(handle)]=raw.hex()
                self.compare(dict(operation='item-use-command',state=state,input=dict(selectionIndex=7)))

    def test_compound_charged_item_in_real_merchant_context_matches_native(self):
        original,handle=self.junk_sale_state(kind=4,subtype=1,shop=0)
        original=step(dict(operation='inventory-transfer',state=original,input=dict(handle=handle,destination='hand')))['state']
        data=bytearray.fromhex(original['data']);struct.pack_into('<H',data,0xb6,0)
        raw=bytearray.fromhex(original['records'][str(handle)])[:12]+bytearray(30);raw[8]=0x64;raw[10]=0x33
        struct.pack_into('<5H',raw,12,0,11,0,0,0);struct.pack_into('<5H',raw,22,0x1000,0,0,0,0);struct.pack_into('<5H',raw,32,0x1064,0,20,8,0)
        state=dict(original,data=data.hex(),records=dict(original['records'],**{str(handle):raw.hex()}))
        self.compare(dict(operation='item-use-command',state=state,input=dict(selectionIndex=7)))

    def test_charged_native_price_debit_preserves_packed_low_bits(self):
        source=dict(self.traces[0]['before'],records=dict(self.traces[0]['before']['records']))
        data=bytearray.fromhex(source['data']);struct.pack_into('<H',data,0x5ae,65535);source['data']=data.hex()
        executable=(ROOT.parent/'castwind/castle1/CASTLE1.EXE').read_bytes()
        ne=struct.unpack_from('<I',executable,60)[0]
        word=lambda offset:struct.unpack_from('<H',executable,offset)[0]
        descriptor=ne+word(ne+34)+14*8
        builder=executable[word(descriptor)<<word(ne+50):]
        for kind,subtype in ((3,2),(4,2),(3,0),(4,0)):
            rate=struct.unpack_from('<I',builder,(0x22d9 if kind==3 else 0x1f7f)+subtype*14)[0]
            made=step(dict(operation='item-factory',state=source,input=dict(kind=kind,subtype=subtype,mode=64,depth=10,attachToBag=True)))
            handle=made['result']
            held=step(dict(operation='inventory-transfer',state=made['state'],input=dict(handle=handle,destination='hand')))['state']
            for low in range(4):
                for packed in ((low,) if subtype==0 else (low,4+low,8+low)):
                    for price in dict.fromkeys((0,max(0,rate-1),rate,0xffffffff)):
                        with self.subTest(kind=kind,packed=packed,price=price):
                            state=dict(held,records=dict(held['records']))
                            item=bytearray.fromhex(state['records'][str(handle)]);struct.pack_into('<H',item,14,packed);struct.pack_into('<I',item,2,price)
                            state['records'][str(handle)]=item.hex()
                            inputs=dict(selectionIndex=7)
                            if packed>=4:inputs.update(dict(cancel=True) if kind==3 else dict(cancelIdentify=True))
                            native,_=self.compare(dict(operation='item-use-command',state=state,input=inputs))
                            after=bytes.fromhex(native['state']['records'][str(handle)])
                            self.assertEqual(struct.unpack_from('<H',after,14)[0],packed-4 if packed>=4 else packed)
                            self.assertEqual(struct.unpack_from('<I',after,2)[0],(price-rate)&0xffffffff if packed>=4 and subtype else price)

    def test_reserved_item_repeat_caller_states_match_native(self):
        protocol=json.loads((ROOT/'analysis/recovery/episode-1-item-repeat-protocol.json').read_text())
        for case in protocol['heldOutCases']:
            with self.subTest(case=case['id']):
                source=json.loads(json.dumps(self.traces[case['traceIndex']]['before']))
                made=step(dict(operation='item-factory',state=source,input=dict(kind=1,subtype=0,mode=64,depth=3,attachToBag=True)))
                transferred,_=self.compare(dict(operation='inventory-transfer',state=made['state'],input=dict(handle=made['result'],destination='hand')))
                state=transferred['state'];data=bytearray.fromhex(state['data'])
                if data[0x4eb6]==4:
                    print('HELD_OUT_ITEM_REPEAT_RESULT '+json.dumps(dict(id=case['id'],outcome='matched-preparation-death',limitation='Native inventory-transfer scheduler killed the player before item-use; repeat dispatch not validated for this case.')))
                    continue
                self.assertEqual(data[0x4eb6],1,'Held-out preparation must preserve a normal living command state')
                for offset,value in ((0xb6,0),(0x32c,case['action']),(0x330,case['repeat']),(0x332,case['firstStep'])):
                    struct.pack_into('<H',data,offset,value)
                state['data']=data.hex()
                native,_=self.compare(dict(operation='item-use-command',state=state,input=dict(selectionIndex=7)))
                print('HELD_OUT_ITEM_REPEAT_RESULT '+json.dumps(dict(id=case['id'],outcome='matched-command',phase=bytes.fromhex(native['state']['data'])[0x4eb6],rngDraws=len(native['randomDraws']))))

    def test_whole_item_queued_movement_uses_phase_not_stale_shop_index(self):
        original,handle=self.inventory_transfer_state(1,0)
        original=step(dict(operation='inventory-transfer',state=original,input=dict(handle=handle,destination='hand')))['state']
        for shop in (0,7,65535):
            for repeat in (0,1):
                with self.subTest(shop=shop,repeat=repeat):
                    state=json.loads(json.dumps(original));data=bytearray.fromhex(state['data'])
                    for offset,value in ((0x5ae,shop),(0xb6,0),(0x32c,43),(0x330,repeat),(0x332,1)):
                        struct.pack_into('<H',data,offset,value)
                    state['data']=data.hex()
                    native,_=self.compare(dict(operation='item-use-command',state=state,input=dict(selectionIndex=7)))
                    self.assertEqual(bytes.fromhex(native['state']['data'])[0x4eb6],1)

    def test_whole_item_repeat_experience_pause_and_resume(self):
        with gzip.open(ROOT/'analysis/recovery/episode-1-global-cache-arena-regression.json.gz','rt') as stream:source=json.load(stream)['state']
        source=json.loads(json.dumps(source));initial=bytearray.fromhex(source['data'])
        registry=str(struct.unpack_from('<H',initial,0x4eba)[0]);roster=bytearray.fromhex(source['records'][registry])
        struct.pack_into('<H',roster,0,0);source['records'][registry]=roster.hex()
        initial[0xce2:0xce2+64*64*3]=bytes(64*64*3)
        initial[0x4d1c:0x4d1e]=bytes((5,5));struct.pack_into('<HH',initial,0x480,12,12)
        for x in range(1,11):off=0xce2+(5*64+x)*3;initial[off:off+2]=bytes((2,6))
        source['data']=initial.hex()
        made=step(dict(operation='item-factory',state=source,input=dict(kind=1,subtype=0,mode=64,depth=3,attachToBag=True)))
        handle=made['result'];original=step(dict(operation='inventory-transfer',state=made['state'],input=dict(handle=handle,destination='hand')))['state']
        for five_seconds,choices in ((tick,choice) for tick in (11,8) for choice in ([],[0])):
            with self.subTest(fiveSeconds=five_seconds,spellChoices=choices):
                state=json.loads(json.dumps(original));data=bytearray.fromhex(state['data'])
                data[0xce2:0xce2+64*64*3]=bytes(64*64*3)
                data[0x4d1c:0x4d1e]=bytes((5,5));struct.pack_into('<HH',data,0x480,12,12)
                for x in range(1,11):off=0xce2+(5*64+x)*3;data[off:off+2]=bytes((2,6))
                for offset,value in ((0x5ae,65535),(0xb6,0),(0x32c,45),(0x330,1),(0x332,1),(0x4d04,1)):
                    struct.pack_into('<H',data,offset,value)
                struct.pack_into('<II',data,0x4d06,0,0);struct.pack_into('<10h',data,0x81c,*([-1]*10))
                data[0x4c56:0x4c59]=bytes((five_seconds,4,9));struct.pack_into('<5H',data,0x4de0,1,103,0,0,0)
                self.assertEqual(data[0x4eb6],1,'XP preparation must be alive before Use')
                state['data']=data.hex()
                native,managed=self.compare_movement_with_declared_paint_host(dict(operation='item-use-command',state=state,input=dict(selectionIndex=7,spellChoices=choices)),logical_heap_handles=True)
                self.assertEqual(native.get('pendingSpellChoice'),managed.get('pendingSpellChoice'))
                if not choices:
                    self.assertIsNotNone(native['pendingSpellChoice'])
                    if five_seconds==8:self.assertGreater(bytes.fromhex(native['state']['data'])[0x4d1d],5,'XP must occur inside repeated movement')
                else:self.assertIsNone(native['pendingSpellChoice'])

    def test_whole_item_repeat_retains_action_until_native_tail_consumes_queue(self):
        original,handle=self.inventory_transfer_state(1,0)
        original=step(dict(operation='inventory-transfer',state=original,input=dict(handle=handle,destination='hand')))['state']
        for repeat in (0,1):
            for action in (*range(1,9),*range(43,51)):
                with self.subTest(repeat=repeat,action=action):
                    state=json.loads(json.dumps(original));data=bytearray.fromhex(state['data'])
                    for offset,value in ((0xb6,0),(0x32c,action),(0x330,repeat),(0x332,1)):
                        struct.pack_into('<H',data,offset,value)
                    state['data']=data.hex()
                    native,_=self.compare_movement_with_declared_paint_host(dict(operation='item-use-command',state=state,input=dict(selectionIndex=7)))
                    self.assertEqual(struct.unpack_from('<H',bytes.fromhex(native['state']['data']),0x330)[0],0)

    def test_whole_use_initial_command_with_existing_target_continuations(self):
        state=dict(self.traces[0]['before'],records=dict(self.traces[0]['before']['records']))
        data=bytearray.fromhex(state['data']);struct.pack_into('<H',data,0x5ae,65535)
        struct.pack_into('<HH',data,0x412c,2048,2048);state['data']=data.hex()
        made=step(dict(operation='item-factory',state=state,input=dict(kind=3,subtype=2,mode=64,depth=10,attachToBag=True)))
        state=step(dict(operation='inventory-transfer',state=made['state'],input=dict(handle=made['result'],destination='hand')))['state']
        for cancel in (True,False):
            with self.subTest(cancel=cancel):
                inputs=dict(selectionIndex=7)
                if cancel:inputs['cancel']=True
                else:inputs.update(target=[19,19],animationClockCentiseconds=list(range(0,102400,100)))
                native,_=self.compare(dict(operation='item-use-command',state=state,input=inputs),normalize_actor_refresh=not cancel)
                if not cancel:self.assertGreater(native['nativeActorRefreshCalls'],0)
                self.assertTrue(native['oracleContract']['wholeInitialCommand'])
                self.assertFalse(native['oracleContract']['wholeTargetLifecycle'])
                if cancel:self.assertIn('Command Aborted.',native['messages'])
                else:self.assertTrue(native['randomDraws'])

    def test_whole_use_menu_refresh_preserves_surviving_belt_entry_and_tail(self):
        for variant in ('retained-canonical','retained-class40','consumed-kind5','consumed-water','retained-canonical-future-unknown-belt'):
            with self.subTest(variant=variant):
                state,water=self.inventory_transfer_state(kind=1,subtype=0,with_belt=True)
                made=step(dict(operation='item-factory',state=state,input=dict(kind=5,subtype=10,mode=6,depth=8,attachToBag=True)))
                survivor=made['result']
                state=step(dict(operation='inventory-transfer',state=made['state'],input=dict(handle=survivor,destination='belt',slot=0)))['state']
                if variant=='consumed-water':handle=water
                else:
                    made=step(dict(operation='item-factory',state=state,input=dict(kind=5,subtype=10,mode=6,depth=8,attachToBag=True)))
                    state=made['state'];handle=made['result']
                    record=bytearray.fromhex(state['records'][str(handle)])
                    struct.pack_into('<5H',record,12,0x1091,0,15,1,0);record[9]|=1
                    if variant=='retained-class40':record[8]=(record[8]&~0xc0)|0x40
                    if variant=='consumed-kind5':record[8]|=0x10
                    state=dict(state,records=dict(state['records'],**{str(handle):record.hex()}))
                state=step(dict(operation='inventory-transfer',state=state,input=dict(handle=handle,destination='hand')))['state']
                data=bytearray.fromhex(state['data'])
                if 'future' in variant:
                    raw=bytearray.fromhex(state['records'][str(survivor)]);raw[9]&=~1
                    struct.pack_into('<H',raw,12,0x50a6)
                    struct.pack_into('<I',raw,18,struct.unpack_from('<I',data,0x3cfa)[0]+100000)
                    state=dict(state,records=dict(state['records'],**{str(survivor):raw.hex()}))
                struct.pack_into('<3H',data,0x4158,0xaaaa,0xbbbb,0xcccc)
                state=dict(state,data=data.hex())
                native,_=self.compare(dict(operation='item-use-command',state=state,input=dict(selectionIndex=7)))
                after=bytes.fromhex(native['state']['data'])
                expected=7 if variant.startswith('retained-canonical') else 15
                self.assertEqual(struct.unpack_from('<3H',after,0x4158),(expected,15,0xcccc))
                self.assertEqual([entry['selectionIndex'] for entry in native['useCommandMenu']['entries']],[7,15])
                if variant.startswith('consumed'):self.assertNotIn(str(handle),native['state']['records'])
                self.assertIn(str(survivor),native['state']['records'])
                self.assertTrue(native['oracleContract']['wholeInitialCommand'])

    def test_application_load_retains_host_viewport_and_conditionally_recenters(self):
        base={'dimensions':[640,480],'views':[{'path':[13],'rect':[20,30,240,160]}]}
        small={'viewportSize':[6,12],'clientSize':[192,384]}
        cases=(('default',None,[0,0],[27,28]),
               ('retained-old-bounds',small,[0,0],[27,28]),
               ('recenter',dict(small,origin=[0,0],margins=[0,0],centers=[3,6]),[10,11],[16,23]),
               ('already-visible',dict(small,origin=[10,11],margins=[0,0],centers=[3,6]),[10,11],[16,23]))
        saved=None
        for name,host,origin,end in cases:
            with self.subTest(host=name):
                specification=dict(base)
                if host is not None:specification['loadHostContext']=host
                process=subprocess.run([sys.executable,str(ROOT/'analysis/check_application_save.py'),'--window-contract'],
                    input=json.dumps(specification),text=True,capture_output=True,check=True)
                result=json.loads(process.stdout)
                if saved is None:saved=result['save']
                self.assertEqual(result['save'],saved,'Host override belongs AFTER saving, never edits saved bytes')
                before,after=result['loadHostBefore'],result['loadHostAfter']
                self.assertEqual(after['viewportSize'],[27,28] if host is None else host['viewportSize'])
                self.assertEqual(after['clientSize'],[0,0] if host is None else host['clientSize'])
                self.assertEqual(after['origin'],origin);self.assertEqual(after['end'],end)
                self.assertEqual(after['margins'],before['margins']);self.assertEqual(after['centers'],before['centers'])
                self.assertEqual(len(result['loadViewportCalls']),1)
                call=result['loadViewportCalls'][0]
                self.assertEqual(call['callerReturn']['ip'],0x1663)
                self.assertEqual(call['arguments'],[1,13,17])
                self.assertEqual(call['entry'],before);self.assertEqual(call['returned'],after)
                self.assertEqual(result['inventoryBefore'],result['inventoryAfter'])

    def test_application_save_live_windows_refresh_exit_and_ordinary_movement(self):
        # Original WM_CREATE/writer/loader, then actual33 refresh +34 exit. This
        # is a development comparison, not a captured application-save fixture.
        specification = {
            'dimensions': [640, 480], 'newContainers': [{'ground': True}],
            'views': [{'path': [], 'rect': [20, 30, 240, 160]}, {'path': [14], 'rect': [260, 30, 240, 160]}],
            'openInventoryAfterLoad': True, 'closeInventoryAfterLoad': True,
            'requireGroundBinding': True, 'selectAfterLoad': [0, 1],
        }
        process = subprocess.run([sys.executable, str(ROOT / 'analysis/check_application_save.py'), '--window-contract'],
                                 input=json.dumps(specification), text=True, capture_output=True, check=True)
        result = json.loads(process.stdout)
        self.assertEqual(result['inventoryExit']['phaseBefore'], 2)
        self.assertEqual(result['inventoryExit']['phaseAfter'], 1)
        ground = next(view for view in result['inventoryExit']['views'] if view['ground'])
        self.assertEqual((ground['owner'], ground['selected']), (0, 0))
        self.assertEqual(result['inventoryExit']['commandStateBefore'], result['inventoryExit']['commandStateAfter'])
        self.assertEqual(result['inventoryBefore'], result['inventoryAfter'])
        self.assertEqual([selection['slot'] for selection in result['selections']], [0, 0])
        state = {key: result[key] for key in ('data', 'records', 'nextHandle', 'levelCaches')}
        request = {'operation': 'queued-movement', 'state': state, 'input': {'action': 1}}
        native, managed = self.compare(request)
        self.assertEqual(native['randomDraws'], [])
        self.assertEqual(bytes.fromhex(native['state']['data'])[0x4eb6], 1)
        self.assertEqual(int.from_bytes(bytes.fromhex(native['state']['data'])[0x4cbc:0x4cbe], 'little'), 2)

    def test_container_double_click_retains_native_ground_shop_index_guard(self):
        for ground in (False,True):
            for shop in (0,7,65535):
                with self.subTest(ground=ground,shop=shop):
                    permitted=not ground or shop==65535
                    specification = {
                        'dimensions':[640,480],
                        'newContainers':[{'ground':True} if ground else {'parentPath':[13]}],
                        'views':[{'path':[] if ground else [13],'rect':[20,30,240,160]}],
                        'doubleClickAfterLoad':[{'sourceIndex':0,'slot':0,'markFirstOpen':True,
                            'retainedShopIndex':shop,'expected':'created' if permitted else 'merchant-refused'}],
                    }
                    process=subprocess.run([sys.executable,str(ROOT/'analysis/check_application_save.py'),'--window-contract'],
                        input=json.dumps(specification),text=True,capture_output=True,check=True)
                    result=json.loads(process.stdout);opened=result['opened'][0]
                    self.assertEqual(bytes.fromhex(result['data'])[0x4eb6],1)
                    self.assertEqual(opened['countAfter']-opened['countBefore'],int(permitted))
                    self.assertEqual(opened['flagsAfter'] & 8,0 if permitted else 8)

    def test_ground_container_open_normal_exit_preserves_items_and_next_move(self):
        specification = {
            'dimensions': [640, 480], 'newContainers': [{'ground': True}],
            'views': [{'path': [], 'rect': [20, 30, 240, 160]}, {'path': [14], 'rect': [260, 30, 240, 160]}],
            'openInventoryAfterLoad': True, 'closeInventoryAfterLoad': True, 'requireGroundBinding': True,
            'doubleClickAfterLoad': [{'sourceIndex': 0, 'slot': 0, 'markFirstOpen': True, 'expected': 'created'}],
        }
        process = subprocess.run([sys.executable, str(ROOT / 'analysis/check_application_save.py'), '--window-contract'],
                                 input=json.dumps(specification), text=True, capture_output=True, check=True)
        result = json.loads(process.stdout); opened = result['opened'][0]; exited = result['inventoryExit']
        self.assertEqual((opened['countBefore'], opened['countAfter']), (2, 3))
        self.assertEqual([(page['mode'], page['page']) for page in opened['storyRequests']], [(1, 6)])
        self.assertEqual(exited['removedOwners'], [opened['target']])
        self.assertEqual(len(exited['views']), 2)
        self.assertEqual((exited['views'][0]['owner'], exited['views'][0]['selected']), (0, 0))
        self.assertEqual(bytes.fromhex(result['records'][str(opened['target'])])[8] & 8, 0)
        self.assertEqual(exited['commandStateBefore'], exited['commandStateAfter'])
        state = {key: result[key] for key in ('data', 'records', 'nextHandle', 'levelCaches')}
        native, _ = self.compare({'operation': 'queued-movement', 'state': state, 'input': {'action': 1}})
        self.assertEqual(native['randomDraws'], [])
        self.assertEqual(bytes.fromhex(native['state']['data'])[0x4eb6], 1)

    def test_application_save_window_capacity_original_double_click(self):
        for expected, count in [('capacity-refused', 8), ('existing-activated', 8), ('created', 7)]:
            with self.subTest(expected=expected):
                views = [{'path': [13], 'rect': [20, 30, 240, 160]} for _ in range(count)]
                if expected == 'existing-activated': views[1]['path'] = [13, 0]
                specification = {'dimensions': [640, 480], 'newContainers': [{'parentPath': [13]}], 'views': views,
                                 'doubleClickAfterLoad': [{'sourceIndex': 0, 'slot': 0, 'markFirstOpen': True, 'expected': expected}]}
                process = subprocess.run([sys.executable, str(ROOT / 'analysis/check_application_save.py'), '--window-contract'],
                                         input=json.dumps(specification), text=True, capture_output=True, check=True)
                outcome = json.loads(process.stdout)['opened'][0]
                self.assertEqual(outcome['countAfter'], 8)
                self.assertEqual(outcome['activeAfter'], 1 if expected == 'existing-activated' else 0)
                self.assertEqual(outcome['flagsAfter'] & 8, 0 if expected == 'created' else 8)
                self.assertEqual([(page['mode'], page['page']) for page in outcome['storyRequests']], [(1, 6)] if expected == 'created' else [])
                self.assertEqual([message[:3] for message in outcome['messages']], [[0, 0x157, 0x404]] if expected == 'capacity-refused' else [])

    def test_window_close_compaction_layout_and_semantic_selection(self):
        state,_=self.inventory_transfer_state(kind=1,subtype=0,with_belt=True)
        carried=step(dict(operation='item-factory',state=state,input=dict(kind=16,subtype=1,mode=64,depth=8,attachToBag=True)))
        carried_handle=carried['result'];state=carried['state']
        made=step(dict(operation='item-factory',state=state,input=dict(kind=5,subtype=10,mode=6,depth=8,attachToBag=True)))
        handle=made['result'];state=step(dict(operation='inventory-transfer',state=made['state'],input=dict(handle=handle,destination='hand')))['state']
        record=bytearray.fromhex(state['records'][str(handle)]);struct.pack_into('<5H',record,12,0x1091,0,15,1,0)
        state=dict(state,records=dict(state['records'],**{str(handle):record.hex()}));data=bytearray.fromhex(state['data'])
        y,x=data[0x4d1c:0x4d1e];nx=x+1 if x<63 else x-1;action=3 if nx>x else 7
        index=next(i for i in range(1,256) if struct.unpack_from('<H',data,0x4960+i*2)[0]==0)
        obj=state['nextHandle'];state['nextHandle']=obj+2;state['records'][str(obj)]=bytes((0,0,0,0,0,12,0,0)).hex()
        struct.pack_into('<H',data,0x4960+index*2,obj)
        origin=0xce2+(y*64+x)*3;target=0xce2+(y*64+nx)*3
        data[origin:origin+3]=bytes((1,0,0));data[target:target+3]=bytes((1,1,index));data[0x4d1e:0x4d20]=bytes((y,x))
        for offset,value in ((0x4d88,1),(0x4d8a,0),(0x4cbc,0),(0x508,0)):struct.pack_into('<H',data,offset,value)
        state=step(dict(operation='queued-movement',state=dict(state,data=data.hex()),input=dict(action=action)))['state']
        data=bytes.fromhex(state['data']);player=bytes.fromhex(state['records'][str(struct.unpack_from('<H',data,0x4dea)[0])])
        bag=struct.unpack_from('<H',player,108)[0];belt=struct.unpack_from('<H',player,63)[0];stock=struct.unpack_from('<H',data,0x52e)[0]
        foreign=[]
        for subtype in (1,2):
            made=step(dict(operation='item-factory',state=state,input=dict(kind=16,subtype=subtype,mode=64,depth=8,attachToContainer=stock)))
            foreign.append(made['result']);state=made['state']
            self.assertEqual(struct.unpack_from('<H',bytes.fromhex(state['records'][str(made['result'])]),10)[0],stock)
        for _ in range(4):state=step(dict(operation='item-factory',state=state,input=dict(kind=1,subtype=0,mode=64,depth=8,attachToBag=True)))['state']
        for layout in (0,1):
            for label,order,active,width,height,scroll in (
                    ('first',[foreign[0],bag,belt,carried_handle],2,640,480,0),
                    ('middle',[bag,foreign[0],belt,carried_handle],2,640,480,0),
                    ('last',[bag,belt,carried_handle,foreign[0]],3,640,480,0),
                    ('multi',[bag,foreign[0],belt,foreign[1]],3,640,480,0),
                    ('sentinel',[bag,foreign[0],belt,foreign[1]],65535,640,480,0),
                    ('scroll',[bag,foreign[0],belt,foreign[1]],2,100,100,1),
                    ('only',[foreign[0]],0,640,480,0)):
                with self.subTest(layout=layout,case=label):
                    data=bytearray.fromhex(state['data']);count=len(order)
                    before_height=80 if scroll else 320;before_top=60 if scroll else 140
                    for row_index,owner in enumerate(order):
                        row=bytearray(17);struct.pack_into('<H',row,0,10+row_index)
                        bounds=[max(28+row_index*168,24),max(before_top,40),min(188+row_index*168,24+width),min(before_top+before_height,40+height)]
                        if bounds[0]>=bounds[2] or bounds[1]>=bounds[3]:bounds=[0,0,0,0]
                        struct.pack_into('<4h',row,2,*bounds)
                        row[10]=2
                        owner_count=struct.unpack_from('<H',bytes.fromhex(state['records'][str(owner)]),36)[0]
                        struct.pack_into('<HH',row,13,0 if owner_count else 65535,owner)
                        data[0x4b60+row_index*17:0x4b71+row_index*17]=row
                    struct.pack_into('<H',data,0x4cbc,count);struct.pack_into('<H',data,0x4914,active);struct.pack_into('<H',data,0x1ca,layout)
                    windows=[]
                    for i,owner in enumerate(order):
                        owner_count=struct.unpack_from('<H',bytes.fromhex(state['records'][str(owner)]),36)[0]
                        visible=max(1,before_height//80);maximum=max(0,(owner_count+1)//2-visible)
                        top=scroll if owner==bag else 0
                        self.assertLessEqual(top,maximum)
                        windows.append(dict(handle=10+i,clientRect=[0,0,160,before_height],windowRect=[24+i*168,before_top-20,192+i*168,before_top+before_height+4],
                            clientOrigin=[28+i*168,before_top],scrollTop=top,maxScroll=maximum,visibleRows=visible))
                    context=dict(parent=dict(handle=1,clientRect=[0,0,width,height],windowRect=[20,20,width+28,height+44],clientOrigin=[24,40]),windows=windows)
                    survivors=[i for i,owner in enumerate(order) if owner not in foreign]
                    if survivors:
                        selected=survivors[0];owner=order[selected]
                        # Desired slot is declared BEFORE native execution. Narrow layout
                        # yields one column; layout OFF retains its two original columns.
                        slot=scroll*(1 if layout and width==100 else 2)
                        raw=bytes.fromhex(state['records'][str(owner)])
                        expected=struct.unpack_from('<H',raw,43+slot*5)[0]
                        context['selectionChecks']=[dict(handle=10+selected,clientPoint=[0,0],expectedSlot=slot,expectedHandle=expected)]
                    request=dict(operation='item-use-command',state=dict(state,data=data.hex()),input=dict(selectionIndex=7),inventoryWindowContext=context)
                    native,managed=self.compare(request,project_inventory_view=True)
                    after=bytes.fromhex(managed['state']['data']);expected_active=active
                    removed=[i for i,owner in enumerate(order) if owner in foreign]
                    for i in reversed(removed):
                        if i<=struct.unpack('<h',struct.pack('<H',expected_active))[0]:expected_active=(expected_active-1)&65535
                    self.assertEqual(struct.unpack_from('<H',after,0x4cbc)[0],len(survivors))
                    self.assertEqual(struct.unpack_from('<H',after,0x4914)[0],expected_active)
                    self.assertEqual([struct.unpack_from('<H',after,0x4b60+i*17)[0] for i in range(len(survivors))],[10+i for i in survivors])
                    self.assertEqual(native['inventoryWindowState']['destroyed'],[10+i for i in reversed(removed)])
                    self.assertEqual(native['state']['records'],managed['state']['records'])

    def test_nonclosing_kind5_shop_use_preserves_live_inventory_windows(self):
        # A5 is a valid explicit factory producer, not evidence of random campaign
        # reachability (its random-selection threshold is zero).
        for branch,placement,phase in (
                ('explicit-a5','hand',1),('explicit-a5','belt',1),
                ('explicit-a5','hand',2),('explicit-a5','belt',2),
                ('a6','hand',2),('a6-reordered','hand',2),
                ('empty-charge','hand',2),('no-use','hand',2),('a6-due','hand',2),
                ('a6-active-shield-boundary','hand',2),('closing-window-owner-clear','hand',2),
                ('closing-window-destroy','hand',2)):
            with self.subTest(branch=branch,placement=placement,phase=phase):
                state,water=self.inventory_transfer_state(kind=1,subtype=0,with_belt=True)
                state=step(dict(operation='inventory-transfer',state=state,input=dict(handle=water,destination='belt',slot=0)))['state']
                box=step(dict(operation='item-factory',state=state,input=dict(kind=16,subtype=1,mode=64,depth=8,attachToBag=True)))
                box_handle=box['result']
                state=box['state']
                if branch=='a6-active-shield-boundary':
                    scroll=step(dict(operation='item-factory',state=state,input=dict(kind=2,subtype=4,mode=64,depth=8,attachToBag=True)))
                    state=step(dict(operation='inventory-transfer',state=scroll['state'],input=dict(handle=scroll['result'],destination='hand')))['state']
                    state=step(dict(operation='item-use-command',state=state,input=dict(selectionIndex=7,
                        animationClockCentiseconds=list(range(0,102400,100)),localDateTime='1993-08-07T14:22:09+00:00')))['state']
                made=step(dict(operation='item-factory',state=state,input=dict(kind=5,
                    subtype=9 if branch=='explicit-a5' else 10,mode=64 if branch=='explicit-a5' else 6,depth=8,attachToBag=True)))
                handle=made['result'];inputs=dict(handle=handle,destination=placement)
                if placement=='belt':inputs['slot']=1
                state=step(dict(operation='inventory-transfer',state=made['state'],input=inputs))['state']
                record=bytearray.fromhex(state['records'][str(handle)])
                if branch=='explicit-a5':self.assertEqual(struct.unpack_from('<H',record,12)[0]&0x3ff,0xa5)
                if branch=='empty-charge':
                    record[8]|=0x20;record[9]&=~1;struct.pack_into('<H',record,14,3)
                if branch=='no-use':record[8]&=~4;record[9]&=~1
                if branch.startswith('closing-window-'):struct.pack_into('<5H',record,22,0x1091,0,15,1,0)
                state=dict(state,records=dict(state['records'],**{str(handle):record.hex()}))
                data=bytearray.fromhex(state['data'])
                if phase==2:
                    y,x=data[0x4d1c:0x4d1e];nx=x+1 if x<63 else x-1;action=3 if nx>x else 7
                    index=next(i for i in range(1,256) if struct.unpack_from('<H',data,0x4960+i*2)[0]==0)
                    obj=state['nextHandle'];state['nextHandle']=obj+2
                    state['records'][str(obj)]=bytes((0,0,0,0,0,12,0,0)).hex()
                    struct.pack_into('<H',data,0x4960+index*2,obj)
                    origin=0xce2+(y*64+x)*3;target=0xce2+(y*64+nx)*3
                    data[origin:origin+3]=bytes((1,0,0));data[target:target+3]=bytes((1,1,index))
                    data[0x4d1e:0x4d20]=bytes((y,x))
                    for offset,value in ((0x4d88,1),(0x4d8a,0),(0x4cbc,0),(0x508,0)):struct.pack_into('<H',data,offset,value)
                    state=step(dict(operation='queued-movement',state=dict(state,data=data.hex()),input=dict(action=action)))['state']
                    data=bytearray.fromhex(state['data'])
                    self.assertEqual(data[0x4eb6],2);self.assertEqual(struct.unpack_from('<H',data,0x5ae)[0],0)
                player=bytes.fromhex(state['records'][str(struct.unpack_from('<H',data,0x4dea)[0])])
                bag=struct.unpack_from('<H',player,43+13*5)[0];belt=struct.unpack_from('<H',player,43+4*5)[0]
                self.assertEqual(struct.unpack_from('<H',bytes.fromhex(state['records'][str(box_handle)]),10)[0],bag)
                owners=[bag,belt,box_handle]
                if branch.startswith('closing-window-'):owners[2]=struct.unpack_from('<H',data,0x52e)[0]
                if branch=='a6-reordered':owners.reverse()
                rows=bytearray()
                for index,owner in enumerate(owners):
                    row=bytearray(17);struct.pack_into('<H',row,0,10+index)
                    row[11]=int(branch=='a6-reordered' and index==1)
                    if branch=='closing-window-owner-clear' and index==2:row[11]=1
                    count=struct.unpack_from('<H',bytes.fromhex(state['records'][str(owner)]),36)[0]
                    struct.pack_into('<HH',row,13,0 if count else 65535,owner);rows.extend(row)
                data[0x4b60:0x4b60+len(rows)]=rows;struct.pack_into('<H',data,0x4cbc,len(owners))
                now=struct.unpack_from('<I',data,0x3cfa)[0]
                if branch=='a6-active-shield-boundary':
                    self.assertEqual(struct.unpack_from('<HH',data,0x4e20),(3,0xfffa))
                    struct.pack_into('<H',data,0x4e1e,1)  # Boundary of an actual native-produced Shield expiry.
                    now=now//600*600+590;struct.pack_into('<I',data,0x3cfa,now)
                if branch=='a6-due':
                    roster=bytes.fromhex(state['records'][str(struct.unpack_from('<H',data,0x4eba)[0])])
                    actor=struct.unpack_from('<H',roster,4)[0];raw=bytearray.fromhex(state['records'][str(actor)])
                    struct.pack_into('<I',raw,14,now+1);state['records'][str(actor)]=raw.hex()
                state=dict(state,data=data.hex());before_records=dict(state['records'])
                request=dict(operation='item-use-command',state=state,input=dict(selectionIndex=7 if placement=='hand' else 16))
                if branch=='closing-window-owner-clear':
                    # Same previously refused input: the native two-byte owner clear
                    # is now recovered, including the public merchant-close caller.
                    native,_=self.compare(request)
                    after=bytes.fromhex(native['state']['data'])
                    self.assertEqual(after[0x4b60+2*17+15:0x4b60+3*17],bytes(2))
                    self.assertEqual(native['storyPages'][-1]['page'],15)
                    closed,_=self.compare(dict(operation='merchant-close',state=state,input={}))
                    self.assertEqual(bytes.fromhex(closed['state']['data'])[0x4b60+2*17+15:0x4b60+3*17],bytes(2))
                    continue
                if branch=='closing-window-destroy':
                    # Same formerly unshimmed input: run the original destruction
                    # callback with a declared BEFORE view context, not copied output.
                    raw=bytes.fromhex(state['records'][str(bag)])
                    context=dict(parent=dict(handle=1,clientRect=[0,0,640,480],windowRect=[20,20,668,524],clientOrigin=[24,40]),
                        windows=[dict(handle=10+i,clientRect=[0,0,160,320],windowRect=[24+i*168,120,192+i*168,464],clientOrigin=[28+i*168,140]) for i in range(3)],
                        selectionChecks=[dict(handle=10,clientPoint=[0,0],expectedSlot=0,expectedHandle=struct.unpack_from('<H',raw,43)[0])])
                    for command in (request,dict(operation='merchant-close',state=state,input={})):
                        command=dict(command,inventoryWindowContext=context)
                        native,_=self.compare(command,project_inventory_view=True)
                        self.assertEqual(struct.unpack_from('<H',bytes.fromhex(native['state']['data']),0x4cbc)[0],2)
                        self.assertEqual(native['inventoryWindowState']['destroyed'],[12])
                    continue
                native,managed=self.compare(request)
                after=bytes.fromhex(native['state']['data'])
                self.assertEqual(after[0x4eb6],phase)
                self.assertEqual(after[0x4b60:0x4b60+len(rows)],rows)
                self.assertEqual(struct.unpack_from('<H',after,0x4cbc)[0],3)
                factor,divisor=struct.unpack_from('<H',data,0x4d16)[0],struct.unpack_from('<H',data,0x4d14)[0]
                self.assertEqual(struct.unpack_from('<I',after,0x3cfa)[0]-now,max(1,50*factor//divisor)&65535)
                for owner in owners:self.assertEqual(native['state']['records'][str(owner)],before_records[str(owner)])
                if phase==2:
                    self.assertEqual(after[0x522:0x530],data[0x522:0x530])
                    caption_windows={call['window'] for call in native['nativeWindowTextCalls']}
                    self.assertTrue({10+i for i in range(3) if not rows[i*17+11]&1}<=caption_windows)
                self.assertTrue(native['oracleContract']['wholeInitialCommand'])
                self.assertEqual(managed['evidenceReads'],[])
                if branch=='a6-active-shield-boundary':
                    # Observed original inventory-phase behavior: clock advances,
                    # but an active native-produced expiry is paused, not executed.
                    self.assertEqual(after[0x4e1e:0x4e28],data[0x4e1e:0x4e28])
                    self.assertNotIn('You feel less protected!',native['messages'])

    def test_whole_kind5_use_command_preserves_phase_and_queued_order(self):
        source=dict(self.traces[0]['before'],records=dict(self.traces[0]['before']['records']))
        data=bytearray.fromhex(source['data']);struct.pack_into('<H',data,0x5ae,65535);source['data']=data.hex()
        made=step(dict(operation='item-factory',state=source,input=dict(kind=5,subtype=10,mode=6,depth=8,attachToBag=True)))
        handle=made['result']
        original=step(dict(operation='inventory-transfer',state=made['state'],input=dict(handle=handle,destination='hand')))['state']
        for phase,page,shop in ((1,12,False),(1,15,False),(2,15,False),(2,15,True),(2,10,True)):
            with self.subTest(phase=phase,page=page,shop=shop):
                candidate=dict(original,records=dict(original['records']));data=bytearray.fromhex(candidate['data'])
                item=bytearray.fromhex(candidate['records'][str(handle)])
                if page!=12:struct.pack_into('<5H',item,12,0x1091,0,page,1,0)
                candidate['records'][str(handle)]=item.hex()
                if shop:
                    y,x=data[0x4d1c:0x4d1e];nx=x+1 if x<63 else x-1;action=3 if nx>x else 7
                    index=next(i for i in range(1,256) if struct.unpack_from('<H',data,0x4960+i*2)[0]==0)
                    obj=candidate['nextHandle'];candidate['nextHandle']=obj+2
                    candidate['records'][str(obj)]=bytes((0,0,0,0,0,12,0,0)).hex()
                    struct.pack_into('<H',data,0x4960+index*2,obj)
                    origin=0xce2+(y*64+x)*3;target=0xce2+(y*64+nx)*3
                    data[origin:origin+3]=bytes((1,0,0));data[target:target+3]=bytes((1,1,index))
                    data[0x4d1e:0x4d20]=bytes((y,x))
                    for offset,value in ((0x4d88,1),(0x4d8a,0),(0x4cbc,0),(0x508,0)):struct.pack_into('<H',data,offset,value)
                    candidate['data']=data.hex()
                    candidate=step(dict(operation='queued-movement',state=candidate,input=dict(action=action)))['state']
                    data=bytearray.fromhex(candidate['data'])
                    self.assertEqual(data[0x4eb6],2)
                    self.assertEqual(struct.unpack_from('<H',data,0x5ae)[0],0)
                    stock=struct.unpack_from('<H',data,0x52e)[0];self.assertNotEqual(stock,0)
                else:
                    data[0x4eb6]=phase;candidate['data']=data.hex()
                clock=struct.unpack_from('<I',data,0x3cfa)[0]
                if shop and page==15:
                    partial,_=self.compare(dict(operation='item-use-selection',state=candidate,input=dict(selectionIndex=7)))
                    self.assertEqual(len(partial['randomDraws']),4)
                    self.assertNotEqual(struct.unpack_from('<H',bytes.fromhex(partial['state']['data']),0x32c)[0],0)
                native,managed=self.compare(dict(operation='item-use-command',state=candidate,
                    input=dict(selectionIndex=7,localDateTime='1993-08-07T14:22:09+00:00')))
                contract=native['oracleContract'];self.assertTrue(contract['wholeNativeCommand'])
                self.assertEqual(contract['nativeEntry'],'1000:019c')
                after=bytes.fromhex(native['state']['data'])
                self.assertEqual(after[0x4eb6],1)
                self.assertEqual(native['storyPages'][0]['page'],12 if page==12 else 15)
                self.assertEqual(managed['storyPage'],12 if page==12 else 15)
                if shop:
                    self.assertEqual(struct.unpack_from('<H',after,0x5ae)[0],65535)
                    self.assertEqual(struct.unpack_from('<I',after,0x524)[0],clock)
                    self.assertEqual(struct.unpack_from('<H',after,0x52e)[0],stock)
                    self.assertEqual(struct.unpack_from('<H',after,0x32c)[0],0)
                    self.assertEqual(len(native['randomDraws']),11)
                    self.assertTrue(native['messages'])

    def test_kind20_use_follows_native_properties_not_parchment_profile(self):
        for subtype,variant in ((1,'factory'),(1,'ignored-duration'),(2,'factory'),(2,'ignored-duration'),(1,'spare-inactive'),(2,'retain'),(1,'no-effects')):
            with self.subTest(subtype=subtype,variant=variant):
                state,handle=self.inventory_transfer_state(20,subtype)
                state=step(dict(operation='inventory-transfer',state=state,input=dict(handle=handle,destination='hand')))['state']
                state=dict(state,records=dict(state['records']));raw=bytearray.fromhex(state['records'][str(handle)])
                if variant=='ignored-duration':struct.pack_into('<H',raw,14,1 if subtype==1 else 65535)
                if variant=='spare-inactive':raw.extend(struct.pack('<5H',0x0333,0x4321,0x1234,0x5678,0x9abc));raw[10]=0x22
                if variant=='retain':raw[8]&=~0x10
                if variant=='no-effects':raw[10]=0x10
                state['records'][str(handle)]=raw.hex()
                before=bytes.fromhex(state['data'])
                native,managed=self.compare(dict(operation='item-use-command',state=state,input=dict(selectionIndex=7)))
                self.assertEqual(native['storyPages'],[] if variant=='no-effects' else [dict(mode=1,page=2 if subtype==1 else 5,parent=4660)])
                self.assertEqual(managed['storyPage'],None if variant=='no-effects' else 2 if subtype==1 else 5)
                after=bytes.fromhex(native['state']['data'])
                self.assertEqual(struct.unpack_from('<I',after,0x3cfa)[0]-struct.unpack_from('<I',before,0x3cfa)[0],1)
                self.assertEqual(str(handle) in native['state']['records'],variant=='retain')
                self.assertEqual(native['randomDraws'],[])

    def test_kind20_late_unknown_callback_refuses_whole_command_atomically(self):
        state,handle=self.inventory_transfer_state(20,1)
        state=step(dict(operation='inventory-transfer',state=state,input=dict(handle=handle,destination='hand')))['state']
        state=dict(state,records=dict(state['records']));raw=bytearray.fromhex(state['records'][str(handle)])
        raw.extend(struct.pack('<5H',0x1069,0,25,0,0));raw[10]=0x22;state['records'][str(handle)]=raw.hex()
        result=self.managed_step(dict(operation='item-use-command',state=state,input=dict(selectionIndex=7)))
        self.assertIn('non-target producer25',result['unsupported'])
        for field in ('data','records','nextHandle'):self.assertEqual(result['state'][field],state[field],field)
        self.assertEqual(result['randomDraws'],[]);self.assertEqual(result['messages'],[])
        self.assertEqual(result['evidenceReads'],[]);self.assertIsNone(result['storyPage'])

    def test_kind5_story_effects_follow_live_native_descriptor_order(self):
        source=dict(self.traces[0]['before'],records=dict(self.traces[0]['before']['records']))
        data=bytearray.fromhex(source['data']);struct.pack_into('<H',data,0x5ae,65535)
        source['data']=data.hex()
        created=step(dict(operation='item-factory',state=source,
            input=dict(kind=5,subtype=10,mode=6,depth=8,attachToBag=True)))
        handle=created['result']
        prepared=step(dict(operation='inventory-transfer',state=created['state'],input=dict(handle=handle,destination='hand')))
        self.assertNotIn('error',prepared)
        original=prepared['state'];template=bytes.fromhex(original['records'][str(handle)])
        inactive=struct.pack('<5H',0x0333,0x4321,0x1234,0x5678,0x9abc)
        a6=struct.pack('<5H',0x10a6,0,0,1,0)
        page15=struct.pack('<5H',0x1091,0,15,1,0)
        now=struct.unpack_from('<I',bytes.fromhex(original['data']),0x3cfa)[0]
        cases=[
            ('custom-name-cap14',[a6,inactive],14,'name'),
            ('knowledge-bit-cleared-cap15',[a6,inactive],15,'known'),
            ('class40-unknown-mode2-knowledge',[a6,inactive],2,'class40'),
            ('first-argument20-is-cleared',[struct.pack('<5H',0x10a6,0,0,1,0x9876),inactive],2,None),
            ('a6-second-mutates-inactive-first',[inactive,a6],2,None),
            ('page15-second-mutates-inactive-first',[inactive,page15],2,None),
            ('two-a6-live-order',[a6,a6,inactive],3,None),
            ('a6-then-default-noop',[a6,struct.pack('<5H',0x13fe,0,0,0,0)],2,None),
            ('a6-then-recovered-heal',[a6,struct.pack('<5H',0x1069,0,0,0,0)],2,None),
            ('equal-deadline-skips-then-a6',[struct.pack('<5H',0x5091,4,15,now&65535,now>>16),a6],2,None),
            ('past-deadline-refreshes',[struct.pack('<5H',0x50a6,4,0,(now-1)&65535,(now-1)>>16),inactive],2,None),
            ('past-second-deadline-refreshes',[inactive,struct.pack('<5H',0x50a6,4,0,(now-1)&65535,(now-1)>>16)],2,None),
            ('equal-unknown-is-skipped',[struct.pack('<5H',0x53fe,4,0,now&65535,now>>16),a6],2,None),
            ('equal-timed-is-skipped',[struct.pack('<5H',0xd0a6,4,0,now&65535,now>>16),a6],2,None),
            ('page10-aliases-ending',[struct.pack('<5H',0x1091,0,10,1,0),inactive],2,None),
            ('page2-sets-story-flag',[struct.pack('<5H',0x1091,0,2,1,0),inactive],2,None),
            ('no-use-bit-skips-unknown',[struct.pack('<5H',0x13fe,0,0,0,0),inactive],2,'no-use'),
            ('consumed-kind5',[a6,inactive],2,'consume'),
        ]
        for label,descriptors,capacity,variant in cases:
            with self.subTest(case=label):
                record=bytearray(template[:12])+bytearray(capacity*10)
                record[10]=(capacity<<4)|len(descriptors)
                record[12:12+len(descriptors)*10]=b''.join(descriptors)
                record[12+len(descriptors)*10:]=bytes([0x5a])*(10*(capacity-len(descriptors)))
                records=dict(original['records']);candidate=dict(original,records=records)
                if variant=='known':record[9]^=1
                if variant=='class40':
                    record[8]=(record[8]&~0xc0)|0x40;record[9]&=~1
                if variant=='no-use':
                    record[8]&=~4;record[9]&=~1  # Unknown items remain in original04c4 Use menu.
                if variant=='noop':struct.pack_into('<H',record,22,0x13fe)
                if variant=='consume':record[8]|=0x10
                if variant=='name':
                    name=candidate['nextHandle'];candidate['nextHandle']=name+2
                    records[str(name)]=b'Named native amulet\0'.hex();struct.pack_into('<H',record,6,name)
                records[str(handle)]=record.hex()
                native,managed=self.compare(dict(operation='item-use-selection',state=candidate,
                    input=dict(selectionIndex=7,localDateTime='1993-08-07T14:22:09+00:00',
                        animationClockCentiseconds=list(range(0,102400,100)))))
                expected_windows=[] if variant=='no-use' else [(1,15)] if label in (
                    'page15-second-mutates-inactive-first','page10-aliases-ending') else [(1,2)] if label=='page2-sets-story-flag' else [(3,12)]
                if label=='two-a6-live-order':expected_windows*=2
                self.assertEqual([(page['mode'],page['page']) for page in native['storyPages']],expected_windows)
                self.assertEqual(managed['storyPage'],expected_windows[0][1] if expected_windows else None)
                if variant=='consume':
                    self.assertNotIn(str(handle),native['state']['records'])
                    continue
                after=bytes.fromhex(native['state']['records'][str(handle)])
                if label=='a6-second-mutates-inactive-first':
                    self.assertEqual(struct.unpack_from('<H',after,12)[0]&0x3ff,0x91)
                    self.assertEqual(after[22:32],a6)
                if label=='page15-second-mutates-inactive-first':
                    self.assertEqual(struct.unpack_from('<H',after,12)[0]&0x3ff,0)
                    self.assertEqual(after[22:32],page15)
                if label in ('first-argument20-is-cleared','a6-second-mutates-inactive-first','page15-second-mutates-inactive-first'):
                    self.assertEqual(after[20:22],bytes(2))
                if label=='page2-sets-story-flag':
                    self.assertTrue(bytes.fromhex(native['state']['data'])[0x4eb7]&8)
                if label=='past-second-deadline-refreshes':
                    self.assertEqual(struct.unpack_from('<I',after,28)[0],(now+36000)&0xffffffff)
                self.assertEqual(managed['evidenceReads'],[])
        # The original menu disables future deadlines before1522; do not label a
        # forced direct1522 invocation with such a selection as public-use parity.
        # Executed unsupported descriptors afterA6 must refuse before any mutation.
        for label,descriptors in (
                ('late-unintegrated',[a6,struct.pack('<5H',0x1069,0,10,0,0)]),
                ('late-timed',[a6,struct.pack('<5H',0x90a6,0,0,1,0)]),
                ('ending-before-later-pages',[page15,a6]),
                ('zero-page-count',[a6,struct.pack('<5H',0x1091,0,12,0,0)]),
                ('page-zero',[a6,struct.pack('<5H',0x1091,0,0,1,0)])):
            with self.subTest(refusal=label):
                record=bytearray(template);record[12:32]=b''.join(descriptors)
                candidate=dict(original,records=dict(original['records'],**{str(handle):record.hex()}))
                result=self.managed_step(dict(operation='item-use-selection',state=candidate,input=dict(selectionIndex=7)))
                self.assertIsNotNone(result['unsupported'])
                self.assertEqual(result['state']['data'],candidate['data'])
                self.assertEqual(result['state']['records'],candidate['records'])
                self.assertEqual(result['state']['nextHandle'],candidate['nextHandle'])
                empty_caches=dict(memory={},disk={})
                self.assertEqual(result['state'].get('levelCaches') or empty_caches,candidate.get('levelCaches') or empty_caches)
                self.assertEqual(result['messages'],[])
                self.assertIsNone(result['storyPage'])
                self.assertEqual(result['randomDraws'],[])
                self.assertEqual(result['evidenceReads'],[])

    def test_charged_kind5_packed_charge_branch_matches_native(self):
        source=dict(self.traces[0]['before'],records=dict(self.traces[0]['before']['records']))
        data=bytearray.fromhex(source['data']);struct.pack_into('<H',data,0x5ae,65535);source['data']=data.hex()
        made=step(dict(operation='item-factory',state=source,input=dict(kind=5,subtype=10,mode=6,depth=8,attachToBag=True)))
        handle=made['result']
        original=step(dict(operation='inventory-transfer',state=made['state'],input=dict(handle=handle,destination='hand')))['state']
        template=bytes.fromhex(original['records'][str(handle)])
        now=struct.unpack_from('<I',bytes.fromhex(original['data']),0x3cfa)[0]
        inactive=struct.pack('<5H',0x0333,0,0,0,0)
        cases=[(str(packed),packed,'ordinary') for packed in (*range(8),65535)]
        cases += [('equal-deadline',4,'equal'),('activated',7,'activated'),('consumed-positive',7,'consume'),
                  ('consumed-empty',3,'consume'),('unknown-no-use',7,'no-use'),('late-default-noop',7,'noop')]
        for label,packed,variant in cases:
            with self.subTest(case=label):
                record=bytearray(template);record[8]|=0x20;record[9]&=~1
                struct.pack_into('<I',record,2,0x89abcdef)
                struct.pack_into('<5H',record,12,0x10a6,packed,0,1,0)
                record[22:32]=inactive
                if packed<4:
                    struct.pack_into('<H',record,12,0x13fe)
                    record[22:32]=struct.pack('<5H',0x90a6,0,0,1,0)
                if variant=='equal':
                    struct.pack_into('<H',record,12,0x50a6);struct.pack_into('<I',record,18,now)
                if variant=='activated':struct.pack_into('<5H',record,12,0x1091,packed,15,1,0)
                if variant=='noop':struct.pack_into('<H',record,22,0x13fe)
                if variant=='consume':record[8]|=0x10
                if variant=='no-use':record[8]&=~4
                candidate=dict(original,records=dict(original['records'],**{str(handle):record.hex()}))
                native,managed=self.compare(dict(operation='item-use-selection',state=candidate,
                    input=dict(selectionIndex=7,localDateTime='1993-08-07T14:22:09+00:00')))
                if variant=='consume':
                    self.assertNotIn(str(handle),native['state']['records']);continue
                after=bytes.fromhex(native['state']['records'][str(handle)])
                self.assertEqual(struct.unpack_from('<I',after,2)[0],0x89abcdef)
                self.assertEqual(struct.unpack_from('<H',after,14)[0],packed if packed<4 or variant=='no-use' else packed-4)
                if packed<4:
                    self.assertTrue(after[9]&1)
                    self.assertEqual(after[12:14],record[12:14]);self.assertEqual(after[22:32],record[22:32])
                    self.assertEqual(native['storyPages'],[])
                elif variant in ('equal','no-use'):self.assertEqual(native['storyPages'],[])
                else:
                    page=15 if variant=='activated' else 12
                    self.assertEqual(native['storyPages'][0]['page'],page);self.assertEqual(managed['storyPage'],page)
        # Charge debit and first-descriptor rewrites must both roll back on a later
        # actually executed missing callback; this is not a native parity claim.
        record=bytearray(template);record[8]|=0x20;struct.pack_into('<H',record,14,7)
        struct.pack_into('<H',record,22,0x1069)
        candidate=dict(original,records=dict(original['records'],**{str(handle):record.hex()}))
        result=self.managed_step(dict(operation='item-use-selection',state=candidate,input=dict(selectionIndex=7)))
        self.assertIsNotNone(result['unsupported'])
        self.assertEqual(result['state']['data'],candidate['data']);self.assertEqual(result['state']['records'],candidate['records'])
        self.assertEqual(result['state']['nextHandle'],candidate['nextHandle'])
        empty_caches=dict(memory={},disk={})
        self.assertEqual(result['state'].get('levelCaches') or empty_caches,candidate.get('levelCaches') or empty_caches)
        self.assertEqual(result['randomDraws'],[]);self.assertEqual(result['messages'],[]);self.assertIsNone(result['storyPage'])
        self.assertEqual(result['evidenceReads'],[])

    def test_canonical_amulet_first_and_activated_use_story_counts(self):
        source = dict(self.traces[0]['before'], records=dict(self.traces[0]['before']['records']))
        data = bytearray.fromhex(source['data'])
        struct.pack_into('<H', data, 0x5ae, 0xffff)
        source['data'] = data.hex()
        created = step(dict(operation='item-factory', state=source,
                            input=dict(kind=5, subtype=10, mode=6, depth=8, attachToBag=True)))
        handle = created['result']
        state = created['state']
        # Independent dispatcher steps; public story-window close/lifecycle is covered by
        # BurnedTownEntryStorySelfTest. Only the first page's history flag is set by 1aee.
        for count, page in ((3, 12), (1, 15)):
            with self.subTest(count=count, page=page):
                native, managed = self.compare(dict(operation='item-use', state=state,
                    input=dict(handle=handle, localDateTime='1993-08-07T14:22:09+00:00',
                               animationClockCentiseconds=list(range(0,102400,100)))))
                self.assertEqual([(p['mode'], p['page']) for p in native['storyPages']], [(count, page)])
                self.assertEqual(managed['storyPage'], page)
                after = bytes.fromhex(native['state']['data'])
                self.assertEqual(after[0x4d2e + page], 1)
                before = bytes.fromhex(state['data'])
                for following in range(page + 1, page + count):
                    self.assertEqual(after[0x4d2e + following], before[0x4d2e + following])
                state = native['state']

    def test_cache_comparison_ignores_only_unused_container_slots(self):
        cache = bytearray(16)
        for _ in range(3): cache.extend(bytes((255, 0)) * 16 + bytes((16, 0)))
        table = len(cache); cache.extend(bytes(512))
        struct.pack_into('<H', cache, table + 2, 0x6000)
        struct.pack_into('<H', cache, table + 4, 0x6002)
        cache.extend(bytes((0, 0, 2, 0, 0, 0, 0, 0)))
        empty = bytearray(45); empty[0] = 15; empty[9] = 128; empty[43:45] = b'\x0a\x62'
        cache.extend(empty)
        cache.extend(bytes((0, 0, 2, 0, 0, 0, 0, 0)))
        active = bytearray(45); active[0] = 15; active[9] = 128
        struct.pack_into('<HH', active, 36, 1, 1)
        struct.pack_into('<H', active, 43, 0x6004)
        cache.extend(active)
        item = bytearray(22); item[0] = 1; cache.extend(item)
        normalized = bytes.fromhex(normalize_level_cache_spare_slots(cache))
        empty_start = table + 512 + 8
        active_start = empty_start + 45 + 8
        self.assertEqual(normalized[empty_start + 40:empty_start + 45], bytes(5))
        self.assertEqual(normalized[active_start + 43:active_start + 45], b'\x04\x60')

    def compare(self, request, managed_request=None, allowed_data_differences=(), allowed_freed_records=(), allowed_timed_tail_records=(), logical_heap_handles=False, split_multiline_messages=False, normalize_bitmap_handles=False, normalize_actor_refresh=False, project_inventory_view=False):
        global DENY_EVIDENCE_WRITES
        allowed_freed_records = {int(handle) for handle in allowed_freed_records}
        allowed_timed_tail_records = {int(handle) for handle in allowed_timed_tail_records}
        DENY_EVIDENCE_WRITES = True
        try:
            native = step(request)
        finally:
            DENY_EVIDENCE_WRITES = False
        if request.get('operation','turn') in turn_driver.PAINT_CONTEXT_OPERATIONS and 'paintContext' in request and native.get('nativePaintEvents'):
            # Exact reviewed Tier C brush-origin latch. Preserve raw outputs;
            # actor/map state,05b2,4104 and RNG remain strict. No blanket Run mask.
            ranges=native['paintContract']['tierCDataRanges']
            self.assertEqual([(r['start'],r['endExclusive']) for r in ranges],[(0x5b4,0x5b6)])
            allowed_data_differences=set(allowed_data_differences)|{0x5b4,0x5b5}
        if request.get('operation') == 'player-disarm':
            self.assertEqual(native['oracleContract'],'whole-native-1038:04a4-disarm-36-35-15')
        if request.get('operation') == 'item-use':
            self.assertEqual(native['oracleContract'], turn_driver.ITEM_USE_ORACLE_CONTRACT)
            self.assertFalse(native['oracleContract']['wholeNativeCommand'])
        if request.get('operation') in ('merchant-sale','merchant-buy','inventory-transfer'):
            self.assertEqual(native.get('oracleContract'),'whole-native-1020:0ed0',
                             'A composed helper oracle cannot validate the whole transfer caller')
        managed = self.managed_step(managed_request or request)
        if 'paintContext' in request:
            require_same_paint_host(native['paintContract']['afterHost'],managed['paintHost'])
            self.assertFalse(managed['paintHost']['virtualResources'])
            self.assertEqual(native['nativePaintEvents'],managed['nativePaintEvents'])
        if request.get('operation') in ('container-open', 'container-take'):
            self.assertEqual(native['oracleContract'], managed['oracleContract'])
            self.assertFalse(native['oracleContract']['wholeNativeCommand'])
        self.assertIsNone(managed['unsupported'])
        if request.get("operation") == "player-disarm": self.assertEqual(native["disarmTarget"],managed["disarmTarget"])
        if request.get('operation') == 'item-use-command':
            self.assertTrue(native['oracleContract']['wholeInitialCommand'])
            if 'target' in request['input'] or request['input'].get('cancel'):
                self.assertFalse(native['oracleContract']['wholeTargetLifecycle'])
            entries=native['useCommandMenu']['entries']
            for ordinal,entry in enumerate(entries):
                self.assertEqual(entry['command'],0x77+ordinal)
                self.assertTrue(entry['text'].startswith('&'+chr(65+ordinal)+': '))
            self.assertEqual([(entry['selectionIndex'],entry['text'].split(': ',1)[1],entry['enabled']) for entry in entries],
                [(entry['SelectionIndex'],entry['Name'],entry['Enabled']) for entry in managed['beforeUseMenu']])
        self.assertEqual(managed['evidenceReads'], [], 'Managed step performed a runtime evidence lookup')
        # 1038:0f62 leaves AX from its final Win16 presentation call; the player dispatcher ignores it.
        if request.get('operation') != 'health-rest':
            self.assertEqual(native['result'], managed['result'])
        self.assertEqual(native['randomDraws'], managed['randomDraws'])
        if 'targetPrompts' in native or 'targetPrompts' in managed:
            self.assertEqual(native.get('targetPrompts'), managed.get('targetPrompts'))
        managed_messages = [line for message in managed['messages'] for line in message.splitlines()] if split_multiline_messages else managed['messages']
        self.assertEqual(native['messages'], managed_messages)
        # DS:6000-6fff handle words, 7000-dbff heap backing and e000-ffff stack are normalized via records/nextHandle.
        native_data = bytearray.fromhex(native['state']['data'])[:0x6000]
        managed_data = bytearray.fromhex(managed['state']['data'])[:0x6000]
        if request.get('operation')=='terminal-window':
            self.assertEqual(native['terminalWindowPaints'],managed['terminalWindowPaints'])
            self.assertEqual(native['mainPaintHost']['clientRect'],managed['mainPaintHost']['clientRect'])
            self.assertEqual(exact_rectangle_union(native['mainPaintHost']['dirtyRects']),exact_rectangle_union(managed['mainPaintHost']['dirtyRects']))
            logical=[]
            for formatter in native['nativeTerminalFormatters']:
                current,remaining,base=struct.unpack('<3H',bytes.fromhex(formatter['scratch'])[:6])
                length=len(formatter['text'].encode('latin1'))
                self.assertEqual(base,formatter['destination']);self.assertEqual(current,base+length+1)
                self.assertEqual(remaining,0x7ffe-length);self.assertEqual(bytes.fromhex(formatter['scratch'])[6],0x42)
                logical.append(dict(text=formatter['text'],format=formatter['format'],destinationIdentity='terminal-date-output',position=length+1,remaining=remaining,flags=0x42))
            self.assertEqual(logical,managed['logicalTerminalFormatters'])
            if logical:
                # Exact EpisodeI CRT07e6 transient pointer-role projection ONLY.
                # Raw AFTER states and native destination/stream invariants remain
                # above; count0cce/f, flagcd2, untouchedcd3 and all other DS strict.
                # Source1008:18b8/1b94; streamCCC is separate from FILEtableA30..AC8.
                for offset in (0xccc,0xcd0):
                    native_data[offset:offset+2]=bytes(2);managed_data[offset:offset+2]=bytes(2)
        if project_inventory_view:
            context=request['inventoryWindowContext'];windows=native['inventoryWindowState']
            before=bytes.fromhex(request['state']['data']);count=struct.unpack_from('<H',before,0x4cbc)[0]
            after_count=struct.unpack_from('<H',managed_data,0x4cbc)[0]
            for index in range(after_count):
                hwnd=struct.unpack_from('<H',managed_data,0x4b60+index*17)[0]
                self.assertEqual(windows['windows'][str(hwnd)]['words'][0],index)
            checks=windows['selectionChecks'];self.assertEqual(len(checks),len(context.get('selectionChecks',[])))
            for expected,actual in zip(context.get('selectionChecks',[]),checks):
                self.assertEqual((actual['slot'],actual['selectedHandle']),(expected['expectedSlot'],expected['expectedHandle']))
                index=actual['rowIndex'];owner=struct.unpack_from('<H',managed_data,0x4b60+index*17+15)[0]
                self.assertEqual(actual['owner'],owner)
                raw=bytes.fromhex(managed['state']['records'][str(owner)])
                self.assertEqual(struct.unpack_from('<H',raw,43+actual['slot']*5)[0],actual['selectedHandle'])
            # Tier C: original0956 client/screen rectangles and columns of records
            # active BEFORE this command, including view-only intermediate tail.
            # All other bytes (HWND/flags/selected slot/owner and logical tail) stay strict.
            for index in range(count):
                start=0x4b60+index*17+2
                native_data[start:start+9]=bytes(9);managed_data[start:start+9]=bytes(9)
        if normalize_bitmap_handles:
            # Existing presentation contract: only native LOADBITMAP shim1234 versus
            # headless managed0 in the 24-word array owned by10a0:212a/20f2.
            normalize_native_bitmap_handles(native_data, managed_data)
        if normalize_actor_refresh:
            normalize_actor_refresh_latch(native_data, managed_data, native.get('nativeActorRefreshCalls', 0))
        native_records = {int(handle): bytearray.fromhex(record) for handle, record in native['state']['records'].items()}
        managed_records = {int(handle): bytearray.fromhex(record) for handle, record in managed['state']['records'].items()}
        native_next, managed_next = native['state']['nextHandle'], managed['state']['nextHandle']
        if logical_heap_handles:
            initial = request['state']['records']
            initial_handles = set(map(int, initial))
            native_new = sorted(set(native_records) - initial_handles)
            managed_new = sorted(set(managed_records) - initial_handles)
            self.assertEqual(len(native_new), len(managed_new), 'Native and managed retained different record counts')
            first = max(initial_handles, default=0x5ffe) + 2
            native_handles = {handle: handle for handle in initial_handles}
            managed_handles = {handle: handle for handle in initial_handles}
            native_handles.update((handle, first + index * 2) for index, handle in enumerate(native_new))
            managed_handles.update((handle, first + index * 2) for index, handle in enumerate(managed_new))

            def canonicalize_handles(data, records, handles):
                for offset in range(0x4960, 0x4b60, 2):
                    value = int.from_bytes(data[offset:offset + 2], 'little')
                    if value in handles:
                        data[offset:offset + 2] = handles[value].to_bytes(2, 'little')
                for offset in (0x4154, 0x4de0, 0x4dea, 0x4eba):
                    value = int.from_bytes(data[offset:offset + 2], 'little')
                    if value in handles:
                        data[offset:offset + 2] = handles[value].to_bytes(2, 'little')
                canonical_records = {}
                for handle, record in records.items():
                    canonical_handle = handles.get(handle, handle)
                    canonicalize_record_handles(handle, record, handles)
                    canonical_records[canonical_handle] = record
                return canonical_records

            native_records = canonicalize_handles(native_data, native_records, native_handles)
            managed_records = canonicalize_handles(managed_data, managed_records, managed_handles)
            # 10b0:1c8e leaves its temporary save-buffer cursor/handle in DS:0xcc6-0xccb;
            # 1010:279a leaves its once-per-process timezone initialization sentinel at DS:0xcd4.
            for start, end in ((0xcc6, 0xccc), (0xcd4, 0xcd6)):
                native_data[start:end] = managed_data[start:end]
            native_next = managed_next = first + len(native_new) * 2
        else:
            native_records = {int(handle): bytearray.fromhex(record) for handle, record in native['state']['records'].items()}
            managed_records = {int(handle): bytearray.fromhex(record) for handle, record in managed['state']['records'].items()}
        data_differences = {index for index, (left, right) in enumerate(zip(native_data, managed_data)) if left != right}
        self.assertLessEqual(data_differences, set(allowed_data_differences),
                             {index: (native_data[index], managed_data[index]) for index in data_differences})
        for handle in set(native_records) | set(managed_records):
            if handle not in allowed_freed_records:
                native_record = native_records.get(handle)
                managed_record = managed_records.get(handle)
                if handle in allowed_timed_tail_records and native_record is not None and managed_record is not None:
                    native_record = bytes(native_record); managed_record = bytes(managed_record)
                    count, capacity = struct.unpack_from('<HH', native_record)
                    self.assertEqual(struct.unpack_from('<HH', managed_record), (count, capacity), handle)
                    self.assertEqual(len(native_record), len(managed_record), handle)
                    self.assertEqual(native_record[:4 + count * 10], managed_record[:4 + count * 10], handle)
                elif (native_record is not None and managed_record is not None and
                      is_container_record(native_record) and is_container_record(managed_record)):
                    count, capacity = struct.unpack_from('<HH', native_record, 36)
                    self.assertEqual(struct.unpack_from('<HH', managed_record, 36), (count, capacity), handle)
                    # Container spare slots are overwritten on append; only live child entries are state.
                    self.assertEqual(native_record[:43 + count * 5], managed_record[:43 + count * 5], handle)
                else:
                    self.assertEqual(native_record, managed_record, {
                        'handle': handle,
                        'nativeLength': None if native_record is None else len(native_record),
                        'managedLength': None if managed_record is None else len(managed_record),
                        'nativeFlags': None if native_record is None or len(native_record) < 10 else native_record[9],
                        'managedFlags': None if managed_record is None or len(managed_record) < 10 else managed_record[9],
                        'differences': [] if native_record is None or managed_record is None else
                            [(offset, native_record[offset], managed_record[offset]) for offset in range(min(len(native_record), len(managed_record)))
                             if native_record[offset] != managed_record[offset]][:12]
                    })
        self.assertEqual(native_next, managed_next)
        native_caches = native['state'].get('levelCaches') or {'memory': {}, 'disk': {}}
        managed_caches = managed['state'].get('levelCaches') or {'memory': {}, 'disk': {}}
        native_caches = normalize_level_caches(native_caches)
        managed_caches = normalize_level_caches(managed_caches)
        self.assertEqual(native_caches, managed_caches)
        return native, managed

    def test_original_item_selection_resolves_real_parent_and_rejects_bag(self):
        data=bytearray(65536);struct.pack_into('<H',data,0x4dea,100)
        player=bytearray(120);belt=bytearray(60);belt[0]=15
        struct.pack_into('<H',player,43+4*5,102)
        struct.pack_into('<H',player,43+10*5,104)
        struct.pack_into('<H',player,43+13*5,106)
        struct.pack_into('<H',belt,36,2);struct.pack_into('<H',belt,48,108)
        item=bytearray(22);item[8]=4
        state=dict(data=data.hex(),records={'100':player.hex(),'102':belt.hex(),
                   '104':item.hex(),'106':bytes(60).hex(),'108':item.hex()})
        original=json.dumps(state,sort_keys=True)
        self.assertEqual(turn_driver.original_item_selection(state,10),(100,104))
        self.assertEqual(turn_driver.original_item_selection(state,16),(102,108))
        for selection in (-1,True,65536,15,17,106):
            with self.subTest(selection=selection),self.assertRaises(ValueError):
                turn_driver.original_item_selection(state,selection)
        self.assertEqual(json.dumps(state,sort_keys=True),original)

    def test_original_fixed_item_selection_dispatch_keeps_belt_ownership(self):
        # Development source trace1 is distinct from reserved trace0 inputs.
        source=dict(self.traces[1]['before'],records=dict(self.traces[1]['before']['records']))
        data=bytearray.fromhex(source['data']);struct.pack_into('<H',data,0x5ae,0xffff)
        source['data']=data.hex()
        made=step(dict(operation='item-factory',state=source,
                       input=dict(kind=5,subtype=10,mode=6,depth=8,attachToBag=True)))
        equipped=step(dict(operation='equipment-transfer',state=made['state'],
                           input=dict(handle=made['result'],slot=10,activate=True)))['state']
        player=struct.unpack_from('<H',bytes.fromhex(equipped['data']),0x4dea)[0]
        before=bytes.fromhex(equipped['records'][str(player)])
        used, _ = self.compare(dict(operation='item-use-selection',state=equipped,input=dict(selectionIndex=10)))
        after=bytes.fromhex(used['state']['records'][str(player)])
        self.assertEqual(after[0x3f:0x41],before[0x3f:0x41])
        self.assertEqual(after[43+10*5:45+10*5],before[43+10*5:45+10*5])
        self.assertEqual([(p['mode'],p['page']) for p in used['storyPages']],[(3,12)])
        self.assertTrue(used['oracleContract']['originalSelectionPreserved'])
        self.assertFalse(used['oracleContract']['wholeNativeCommand'])

    def test_original_belt_item_selection_consumes_actual_parent(self):
        # Development trace1/belt1/slot0 is outside the frozen trace0/belt4/5 inputs.
        source=dict(self.traces[1]['before'],records=dict(self.traces[1]['before']['records']))
        data=bytearray.fromhex(source['data']);struct.pack_into('<H',data,0x5ae,0xffff)
        source['data']=data.hex();player=struct.unpack_from('<H',data,0x4dea)[0]
        made=step(dict(operation='item-factory',state=source,
            input=dict(kind=15,subtype=1,mode=64,depth=8,attachToContainer=player,containerSlot=4)))
        belt=made['result']
        made=step(dict(operation='item-factory',state=made['state'],
            input=dict(kind=1,subtype=0,mode=64,depth=8,attachToContainer=belt,containerSlot=0)))
        state=made['state'];water=made['result']
        used, managed=self.compare(dict(operation='item-use-selection',state=state,input=dict(selectionIndex=15)),
                                   logical_heap_handles=True)
        self.assertEqual(used['messages'],['Nothing happens...'])
        self.assertNotIn(str(water),used['state']['records'])
        after=bytes.fromhex(used['state']['records'][str(player)])
        self.assertEqual(struct.unpack_from('<H',after,0x3f)[0],belt)
        self.assertEqual(used['state']['records'],managed['state']['records'])

    def test_original_fixed_use_without_bag_keeps_due_thief_on_actual_belt(self):
        # Consumed development failure: exact existing thief trace2 + native factory setup.
        source=dict(self.thief_traces[2]['before'],records=dict(self.thief_traces[2]['before']['records']))
        player=struct.unpack_from('<H',bytes.fromhex(source['data']),0x4dea)[0]
        before=bytes.fromhex(source['records'][str(player)])
        self.assertEqual(struct.unpack_from('<H',before,43+13*5)[0],0)
        belt=struct.unpack_from('<H',before,0x3f)[0]
        made=step(dict(operation='item-factory',state=source,
            input=dict(kind=5,subtype=10,mode=6,depth=8,attachToContainer=player,containerSlot=10)))
        request=dict(operation='item-use-selection',state=made['state'],input=dict(selectionIndex=10))
        native,_=self.compare(request,logical_heap_handles=True)
        after=bytes.fromhex(native['state']['records'][str(player)])
        self.assertEqual(struct.unpack_from('<H',after,0x3f)[0],belt)
        self.assertEqual(struct.unpack_from('<H',after,43+13*5)[0],0)
        self.assertEqual(native['messages'],['Something seems missing...'])
        self.assertEqual([(d['bound'],d['value']) for d in native['randomDraws']],[(2,1),(2,0),(3,1)])
        oldbelt=bytes.fromhex(made['state']['records'][str(belt)])
        newbelt=bytes.fromhex(native['state']['records'][str(belt)])
        self.assertNotEqual(oldbelt,newbelt)  # Due thief really removed a belt child.
        # Absence is permitted; an unresolved nonzero bag handle must still fail.
        bad=dict(made['state'],records=dict(made['state']['records']))
        raw=bytearray.fromhex(bad['records'][str(player)]);struct.pack_into('<H',raw,43+13*5,65534)
        bad['records'][str(player)]=raw.hex()
        self.managed.stdin.write(json.dumps(dict(request,state=bad))+'\n');self.managed.stdin.flush()
        refused=json.loads(self.managed.stdout.readline())
        self.assertEqual(refused['error'],'Unresolved item handle.')
        self.assertEqual(refused['errorType'],'InvalidDataException')

    def test_bag_item_effect_dispatch_composition_selects_bag_slot_not_logical_handle(self):
        state = step(dict(operation='construct-dungeon', input=dict(seed=0x0c0ffee0, floor=3,
                     difficulty=0, attributes=[46, 46, 46, 46], purchases=0)))['state']
        data = bytearray.fromhex(state['data'])
        player = struct.unpack_from('<H', data, 0x4dea)[0]
        player_record = bytearray.fromhex(state['records'][str(player)])
        bag = struct.unpack_from('<H', player_record, 43 + 13 * 5)[0]
        bag_record = bytearray.fromhex(state['records'][str(bag)])
        count, capacity = struct.unpack_from('<HH', bag_record, 36)
        self.assertLess(count, capacity)
        handle = state['nextHandle']
        item = bytes.fromhex('01000000000000005000100000000000000000000000')
        struct.pack_into('<H', bag_record, 43 + count * 5, handle)
        struct.pack_into('<H', bag_record, 36, count + 1)
        state['records'][str(bag)] = bag_record.hex()
        state['records'][str(handle)] = item.hex()
        state['nextHandle'] = handle + 2
        native, managed = self.compare(dict(operation='item-use', input={'handle': handle}, state=state),
                                       logical_heap_handles=True)
        self.assertEqual(native['messages'], ['Nothing happens...'])
        self.assertEqual(native['state']['records'], managed['state']['records'])

    def test_phase_and_teleport_partial_animation_need_no_setup_clock(self):
        for index in (4,25):
            with self.subTest(index=index):
                original=self.phase_door_traces[0]['before']
                state=dict(original,records=dict(original['records']),nextHandle=max(map(int,original['records']))+2)
                data=bytearray.fromhex(state['data']);data[0x63e+index*12]=3
                struct.pack_into('<HHH',data,0x4cfc,1000,100,100)
                struct.pack_into('<H',data,0x5ae,65535);struct.pack_into('<H',data,0xb6,1);state['data']=data.hex()
                # Existing oracle skips3854 cosmetic pixels/waits; this does not
                # claim the complete native1cb4 real-time polling lifecycle.
                native,managed=self.compare(dict(operation='spell-immediate',state=state,input=dict(index=index)))
                self.assertEqual(native['nativeAnimationClockCalls'],0)
                self.assertEqual(managed['animationClockReads'],0)
                self.assertGreater(len(native['randomDraws']),0)

    def test_phase_door_step_matches_native_overdraw_death(self):
        trace = self.phase_door_traces[3]
        state = dict(trace['before'], records=dict(trace['before']['records']))
        state['nextHandle'] = max(map(int, state['records'])) + 2
        phase_data = bytearray.fromhex(state['data'])
        struct.pack_into('<H', phase_data, 0x5ae, 0xffff)
        state['data'] = phase_data.hex()
        request = dict(operation='spell-phase-door',
                       input={'index': 4, 'animationClockCentiseconds': list(range(0, 102400, 100)),
                              'localDateTime': '1993-08-07T14:22:09+00:00'}, state=state)
        incidental = set(range(0x4140, 0x4144))
        native, managed = self.compare(request, allowed_data_differences=incidental)
        self.assertEqual(native['messages'], ["You don't have enough mana.  Casting this spell may damage your health. Continue?",
                                              *trace['texts']])
        data = bytes.fromhex(native['state']['data'])
        self.assertEqual(data[0x4eb6], 4)
        self.assertEqual(bytes(data[0x4d8e:0x4dde]).split(b'\0')[0], b'Killed by a fatally low Constitution')
        self.assertEqual(native['state']['records'], managed['state']['records'])

    def test_spell_immediate_operation_matches_native_overdraw(self):
        trace = self.phase_door_traces[3]
        state = dict(trace['before'], records=dict(trace['before']['records']))
        state['nextHandle'] = max(map(int, state['records'])) + 2
        phase_data = bytearray.fromhex(state['data'])
        struct.pack_into('<H', phase_data, 0x5ae, 0xffff)
        state['data'] = phase_data.hex()
        request = dict(operation='spell-immediate',
                       input={'index': 4, 'animationClockCentiseconds': list(range(0, 102400, 100)),
                              'localDateTime': '1993-08-07T14:22:09+00:00'}, state=state)
        native, managed = self.compare(request, allowed_data_differences=set(range(0x4140, 0x4144)))
        self.assertEqual(native['messages'][0], "You don't have enough mana.  Casting this spell may damage your health. Continue?")
        self.assertEqual(native['state']['records'], managed['state']['records'])

    def test_magic_arrow_target_and_projectile_completion_match_native(self):
        trace=self.magic_arrow_traces[49]
        state=dict(trace['before'],records=dict(trace['before']['records']))
        state['nextHandle']=max(map(int,state['records']))+2
        data=bytearray.fromhex(state['data']);struct.pack_into('<H',data,0x5ae,0xffff);state['data']=data.hex()
        request=dict(operation='spell-magic-arrow',input={'target':trace['target'],
            'proceed':trace['proceed'],'animationClockCentiseconds':list(range(0,102400,100)),
            'localDateTime':'1993-08-07T14:22:09+00:00'},state=state)
        native,managed=self.compare(request,logical_heap_handles=True,allowed_data_differences={0x4142})
        self.assertEqual(native['state']['records'],managed['state']['records'])

    def test_simple_icon_projectile_wait_is_presentation_only(self):
        from unittest.mock import patch
        self.assertTrue(turn_driver.is_simple_icon_presentation_wait(0x1234,0x1f85,0x1234))
        self.assertTrue(turn_driver.is_simple_icon_presentation_wait(0x1234,0x2095,0x1234))
        self.assertFalse(turn_driver.is_simple_icon_presentation_wait(0x1235,0x1f85,0x1234))
        self.assertFalse(turn_driver.is_simple_icon_presentation_wait(0x1234,0x224f,0x1234))
        for trace_index in (49,54):  # Y-major and X-major native simple-icon branches.
            with self.subTest(trace=trace_index):
                trace=self.magic_arrow_traces[trace_index]
                state=dict(trace['before'],records=dict(trace['before']['records']))
                state['nextHandle']=max(map(int,state['records']))+2
                data=bytearray.fromhex(state['data']);struct.pack_into('<H',data,0x5ae,65535);state['data']=data.hex()
                request=dict(operation='spell-magic-arrow',state=state,input=dict(target=trace['target'],
                    proceed=trace['proceed'],localDateTime='1993-08-07T14:22:09+00:00'))
                native,_=self.compare(request,logical_heap_handles=True,allowed_data_differences={0x4142})
                self.assertGreater(native['nativePresentationWaitSkips'],0)
                self.assertEqual(native['nativeAnimationClockCalls'],0)
                # Execute the SAME original wait with controlled explicit clock inputs.
                # This is a test-only predicate override, never a request/gameplay option.
                original_request=dict(request,input=dict(request['input'],animationClockCentiseconds=list(range(0,102400,100))))
                with patch.object(turn_driver,'is_simple_icon_presentation_wait',return_value=False):
                    original=step(original_request)
                self.assertGreater(original['nativeAnimationClockCalls'],0)
                # As in compare(), native stack/backing bytes are not logical DS.
                self.assertEqual(original['state']['data'][:0xc000],native['state']['data'][:0xc000])
                for key in ('records','nextHandle','levelCaches'):
                    self.assertEqual(original['state'].get(key),native['state'].get(key),key)
                for key in ('messages','randomDraws','storyPages','result','targetPrompts'):
                    self.assertEqual(original.get(key),native.get(key),key)

    def test_container_open_and_nested_take_match_native(self):
        source=dict(self.traces[0]['before'],records=dict(self.traces[0]['before']['records']))
        source['nextHandle']=max(map(int,source['records']))+2
        data=bytearray.fromhex(source['data']);struct.pack_into('<H',data,0x5ae,65535)
        struct.pack_into('<HH',data,0x4cfc,1000,1000)
        source['data']=data.hex()
        weapon=step(dict(operation='item-factory',state=source,input=dict(kind=6,subtype=2,mode=64,depth=10,attachToBag=True)))
        other=step(dict(operation='item-factory',state=weapon['state'],input=dict(kind=6,subtype=3,mode=64,depth=10,attachToBag=True)))
        created=step(dict(operation='item-factory',state=other['state'],input=dict(kind=16,subtype=1,mode=64,depth=10,attachToBag=True)))
        child,container=weapon['result'],created['result']
        base=dict(created['state'],records=dict(created['state']['records']))
        data=bytearray.fromhex(base['data']);player=struct.unpack_from('<H',data,0x4dea)[0]
        bag=struct.unpack_from('<H',bytes.fromhex(base['records'][str(player)]),43+13*5)[0]
        contents=bytearray.fromhex(base['records'][str(bag)]);count=struct.unpack_from('<H',contents,36)[0]
        retained=[contents[40+index*5:45+index*5] for index in range(count)
                  if struct.unpack_from('<H',contents,43+index*5)[0] not in (child,other['result'])]
        contents[40:40+count*5]=b''.join(retained)+bytes((count-len(retained))*5)
        struct.pack_into('<H',contents,36,len(retained))
        base['records'][str(bag)]=contents.hex()
        chest=bytearray.fromhex(base['records'][str(container)])
        native=runpy.run_path(str(Path(__file__).with_name('native_episode_one.py')))
        tables=native['segments'][15]['original']
        weight,bulk=(sum(struct.unpack_from('<II',tables,0x454+subtype*13+4)[column] for subtype in (2,3)) for column in (0,1))
        for offset,addition in ((12,weight),(16,bulk)):
            struct.pack_into('<I',chest,offset,struct.unpack_from('<I',chest,offset)[0]+addition)
        chest.extend(bytes(max(0,50-len(chest))))
        struct.pack_into('<HH',chest,36,2,2);struct.pack_into('<H',chest,43,child);struct.pack_into('<H',chest,48,other['result'])
        base['records'][str(container)]=chest.hex()
        for special in (False,True):
            with self.subTest(open=special):
                state=dict(base,records=dict(base['records']));raw=bytearray(chest)
                raw[8]=(raw[8]&247)|(8 if special else 0);state['records'][str(container)]=raw.hex()
                before_clock=struct.unpack_from('<I',data,0x3cfa)[0]
                actual,managed=self.compare(dict(operation='container-open',state=state,input=dict(container=container)))
                self.assertEqual(actual['randomDraws'],[])
                self.assertEqual(struct.unpack_from('<I',bytes.fromhex(actual['state']['data']),0x3cfa)[0],before_clock)
                self.assertEqual(managed['storyPage'],6 if special else None)
                self.assertEqual([page['page'] for page in actual['storyPages']],[6] if special else [])
        for failure in (False,True):
            with self.subTest(capacityFailure=failure):
                state=dict(base,records=dict(base['records']))
                if failure:
                    raw=bytearray.fromhex(state['records'][str(bag)]);struct.pack_into('<II',raw,20,0,0)
                    state['records'][str(bag)]=raw.hex()
                actual,managed=self.compare(dict(operation='container-take',state=state,input=dict(container=container,handle=child)),logical_heap_handles=True)
                raw=bytes.fromhex(actual['state']['records'][str(container)])
                self.assertEqual(struct.unpack_from('<H',raw,36)[0],1+int(failure))
                self.assertEqual(struct.unpack_from('<H',raw,43)[0],other['result'])
                if failure:self.assertEqual(struct.unpack_from('<H',raw,48)[0],child)
                self.assertEqual(actual['state']['records'],managed['state']['records'])
        quantity=dict(base,records=dict(base['records']))
        raw=bytearray.fromhex(quantity['records'][str(child)]);raw[9]|=8
        quantity['records'][str(child)]=raw.hex()
        request=dict(operation='container-take',state=quantity,input=dict(container=container,handle=child))
        # The combined native container-take caller is still partial; quantity-select
        # separately proves the original modal core. No whole-take success is claimed.
        with self.assertRaisesRegex(NotImplementedError,'1030:23b0'):step(request)
        pending=self.managed_step(request)
        self.assertIsNone(pending['unsupported'])
        self.assertTrue(pending['quantityDialog']['pending'])
        self.assertEqual(pending['state']['records'],quantity['records'])
        self.assertEqual(bytes.fromhex(pending['state']['data'])[0x3cfa:0x3cfe],bytes.fromhex(quantity['data'])[0x3cfa:0x3cfe])
        cancelled=self.managed_step(dict(request,input=dict(container=container,handle=child,quantityText=None)))
        self.assertFalse(cancelled['quantityDialog']['pending'])
        self.assertEqual(cancelled['state']['records'],quantity['records'])
        self.assertEqual(bytes.fromhex(cancelled['state']['data'])[0x3cfa:0x3cfe],bytes.fromhex(quantity['data'])[0x3cfa:0x3cfe])
        self.assertEqual(cancelled['state']['nextHandle'],quantity['nextHandle'])
        self.assertEqual(cancelled['randomDraws'],[])

    def compare_movement_with_declared_paint_host(self,request,**options):
        """Retain raw legacy input, then bind ONLY an explicit valid Win16 host."""
        self.assertIn(request['operation'],('player-run','queued-movement','item-use-command'))
        self.assertNotIn('paintContext',request)
        raw_native=step(request);raw_managed=self.managed_step(request)
        if raw_managed['unsupported'] is not None:
            self.assertGreater(raw_native['nativeUpdateWindowCalls'],0)
            self.assertIn('declared host dirty-region provenance',raw_managed['unsupported'])
            for key in ('data','records','nextHandle'):
                self.assertEqual(raw_managed['state'][key],request['state'][key],f'Unknown host refusal mutated {key}')
            if 'levelCaches' in request['state']:
                self.assertEqual(raw_managed['state']['levelCaches'],request['state']['levelCaches'])
            self.assertEqual(raw_managed['randomDraws'],[])
        else:
            self.compare(request,**options)  # Original nonscrolling input remains strict.
        before=bytes.fromhex(request['state']['data']);host=bytearray(before)
        width=struct.unpack_from('<H',host,0x495e)[0];height=struct.unpack_from('<H',host,0x4d68)[0]
        self.assertGreater(width,0);self.assertGreater(height,0)
        self.assertEqual(struct.unpack_from('<2H',host,0x4140),(0,0),'Expected quiescent cached DC resources')
        for offset,value in ((0x4eae,0x1234),(0x413c,0x7777),(0x413e,0x7778)):
            struct.pack_into('<H',host,offset,value)
        self.assertLessEqual({i for i,(a,b) in enumerate(zip(before,host)) if a!=b},
            {0x4eae,0x4eaf,0x413c,0x413d,0x413e,0x413f})
        # Full dirty is declared host input, not inferred from a gameplay snapshot.
        # Every original position/view size/seed/map/queue/option remains unchanged.
        prepared=dict(request,state=dict(request['state'],data=host.hex()),
            paintContext=dict(clientRect=[0,0,width*32,height*32],dirtyRects=[[0,0,width*32,height*32]]))
        native,managed=self.compare(prepared,**options)
        self.assertEqual(native['nativePaintEvents'],managed['nativePaintEvents'])
        # A Win16 update region is a geometric union, not an ordered API-call log.
        # Preserve raw components until ScrollWindow/BeginPaint; compare exact
        # unions here so redundant invalidations do not become false failures.
        native_regions={hwnd:union for hwnd,regions in native['nativePaintPendingRegions'].items() if (union:=exact_rectangle_union(regions))}
        managed_regions={hwnd:union for hwnd,regions in managed['nativePaintPendingRegions'].items() if (union:=exact_rectangle_union(regions))}
        self.assertEqual(native_regions,managed_regions)
        return native,managed

    def test_whole_continuous_run_initial_corridors(self):
        with gzip.open(ROOT/'analysis/recovery/episode-1-global-cache-arena-regression.json.gz','rt') as stream:source=json.load(stream)['state']
        for option in (0,1):
            for direction in (1,3,5,7):
                with self.subTest(option=option,direction=direction):
                    state=dict(source,records=dict(source['records']))
                    data=bytearray.fromhex(state['data']);struct.pack_into('<H',data,0x5ae,65535)
                    struct.pack_into('<H',data,0xb2,option)
                    # Parameterized valid empty floor; no actors or object aliases in the corridor.
                    data[0xce2:0xce2+64*64*3]=bytes(64*64*3)
                    data[0x4d1c:0x4d1e]=bytes((5,5));struct.pack_into('<HH',data,0x480,12,12)
                    for y in range(1,11):
                        for x in range(1,11):
                            off=0xce2+(y*64+x)*3;data[off]=2;data[off+1]=6
                    state['data']=data.hex()
                    native,managed=self.compare_movement_with_declared_paint_host(dict(operation='player-run',state=state,input=dict(action=direction)),logical_heap_handles=True)
                    self.assertEqual(native['state']['records'],managed['state']['records'])

    def test_whole_run_room_special_boundary_and_queued_time(self):
        with gzip.open(ROOT/'analysis/recovery/episode-1-global-cache-arena-regression.json.gz','rt') as stream:source=json.load(stream)['state']
        for branch in ('boundary','room-enter','room-leave','hidden-trap','known-special','queued-time','notices-queued-time'):
            for option in (0,1):
                with self.subTest(branch=branch,option=option):
                    state=dict(source,records=dict(source['records']))
                    data=bytearray.fromhex(state['data']);struct.pack_into('<H',data,0x5ae,65535);struct.pack_into('<H',data,0xb2,option)
                    data[0xce2:0xce2+64*64*3]=bytes(64*64*3)
                    data[0x4d1c:0x4d1e]=bytes((5,5));struct.pack_into('<HH',data,0x480,12,12)
                    for x in range(1,12):
                        off=0xce2+(5*64+x)*3;data[off]=2;data[off+1]=6
                    event=0xce2+(5*64+7)*3
                    if branch=='room-enter':data[event+1]|=0x20
                    if branch=='room-leave':data[0xce2+(5*64+5)*3+1]|=0x20
                    if branch=='hidden-trap':data[event]=34;data[event+1]&=0xef
                    if branch=='known-special':data[event]=18
                    if branch in ('queued-time','notices-queued-time'):struct.pack_into('<HH',data,0x32c,57,77)
                    if branch=='notices-queued-time':
                        data[0x4c56:0x4c59]=bytes((11,4,9));struct.pack_into('<HH',data,0x4cfc,1,100)
                        struct.pack_into('<5H',data,0x4de0,1,100,20,8,0);struct.pack_into('<5H',data,0x4e1e,1,3,65530,0,0)
                        struct.pack_into('<H',data,0x4d0e,6)
                    state['data']=data.hex()
                    native,managed=self.compare_movement_with_declared_paint_host(dict(operation='player-run',state=state,input=dict(action=3,animationClockCentiseconds=[0,1000])),logical_heap_handles=True)
                    self.assertEqual(native['state']['records'],managed['state']['records'])
                    if branch=='notices-queued-time':self.assertGreaterEqual(len(native['messages']),2)

    def test_whole_run_actor_stop_and_experience_resume(self):
        with gzip.open(ROOT/'analysis/recovery/episode-1-global-cache-arena-regression.json.gz','rt') as stream:source=json.load(stream)['state']
        for branch in ('actor','xp-pending','xp-complete'):
            with self.subTest(branch=branch):
                state=dict(source,records=dict(source['records']));data=bytearray.fromhex(state['data'])
                struct.pack_into('<H',data,0x5ae,65535);data[0xce2:0xce2+64*64*3]=bytes(64*64*3)
                data[0x4d1c:0x4d1e]=bytes((5,5));struct.pack_into('<HH',data,0x480,12,12)
                for x in range(1,11):off=0xce2+(5*64+x)*3;data[off]=2;data[off+1]=6
                inputs=dict(action=3)
                if branch=='actor':
                    registry=str(struct.unpack_from('<H',data,0x4eba)[0]);reg=bytearray.fromhex(state['records'][registry])
                    actor=struct.unpack_from('<H',reg,4)[0];raw=bytearray.fromhex(state['records'][str(actor)])
                    raw[22:24]=bytes((5,9));struct.pack_into('<I',raw,14,struct.unpack_from('<I',data,0x3cfa)[0]+10000)
                    state['records'][str(actor)]=raw.hex();struct.pack_into('<H',reg,0,1);state['records'][registry]=reg.hex()
                    object_handle=struct.unpack_from('<H',data,0x4962)[0];obj=bytearray.fromhex(state['records'][str(object_handle)])
                    struct.pack_into('<H',obj,0,actor);state['records'][str(object_handle)]=obj.hex();data[0xce4+(5*64+9)*3]=1
                    struct.pack_into('<H',data,0x4d20,3)
                else:
                    struct.pack_into('<H',data,0x4d04,1);struct.pack_into('<II',data,0x4d06,0,0)
                    struct.pack_into('<10h',data,0x81c,*([-1]*10));data[0x4c56:0x4c59]=bytes((11,4,9))
                    struct.pack_into('<5H',data,0x4de0,1,103,0,0,0)
                    if branch=='xp-complete':inputs['spellChoices']=[0]
                state['data']=data.hex()
                native,managed=self.compare_movement_with_declared_paint_host(dict(operation='player-run',state=state,input=inputs),logical_heap_handles=True)
                self.assertEqual(native['state']['records'],managed['state']['records'])
                if branch.startswith('xp-'):
                    self.assertEqual(struct.unpack_from('<H',bytes.fromhex(native['state']['data']),0x4d04)[0],2)
                    self.assertEqual(native.get('pendingSpellChoice'),managed.get('pendingSpellChoice'))
                    if branch=='xp-pending':
                        self.assertEqual(native['pendingSpellChoice']['level'],2);self.assertTrue(native['pendingSpellChoice']['choices'])
                    else:self.assertIsNone(native['pendingSpellChoice'])

    def test_whole_run_original_actor_floors_and_death(self):
        with gzip.open(ROOT/'evidence/ghidra/player-two-handed-sword-episode-1.json.gz','rt') as stream:traces=json.load(stream)['itemDrops']
        deaths=0
        for index,trace in enumerate(traces):
            for direction in range(1,9):
                with self.subTest(index=index,direction=direction):
                    state=dict(trace['before'],records=dict(trace['before']['records']))
                    data=bytearray.fromhex(state['data']);struct.pack_into('<H',data,0x5ae,65535);struct.pack_into('<H',data,0x4cfc,1)
                    state.update(data=data.hex(),nextHandle=max(map(int,state['records']))+2)
                    native,managed=self.compare_movement_with_declared_paint_host(dict(operation='player-run',state=state,input=dict(action=direction)),logical_heap_handles=True)
                    self.assertEqual(native['state']['records'],managed['state']['records'])
                    deaths+=bytes.fromhex(native['state']['data'])[0x4eb6]==4
        self.assertEqual(deaths,0,'These original nearby-actor inputs stop before a lethal scheduler step')

    def test_whole_run_due_poison_death(self):
        with gzip.open(ROOT/'analysis/recovery/episode-1-global-cache-arena-regression.json.gz','rt') as stream:source=json.load(stream)['state']
        state=dict(source,records=dict(source['records']));data=bytearray.fromhex(state['data'])
        data[0xce2:0xce2+64*64*3]=bytes(64*64*3);data[0x4d1c:0x4d1e]=bytes((5,5))
        struct.pack_into('<HH',data,0x480,12,12);struct.pack_into('<H',data,0x5ae,65535)
        for x in range(1,11):off=0xce2+(5*64+x)*3;data[off]=2;data[off+1]=6
        struct.pack_into('<H',data,0x4cfc,1);data[0x4c57:0x4c59]=bytes((4,9))
        handle=state['nextHandle'];state['nextHandle']+=2
        state['records'][str(handle)]=struct.pack('<HH5H',1,1,1,32,5,0,0).hex();struct.pack_into('<H',data,0x506,handle)
        state['data']=data.hex()
        native,_=self.compare_movement_with_declared_paint_host(dict(operation='player-run',state=state,input=dict(action=3)),logical_heap_handles=True)
        self.assertEqual(bytes.fromhex(native['state']['data'])[0x4eb6],4)

    def test_manticore_queued_turn_flushes_actual_paint_before_tailspikes(self):
        from unicorn import UC_HOOK_CODE
        from unicorn.x86_const import UC_X86_REG_SP
        traces=json.loads(gzip.decompress((ROOT/'evidence/ghidra/entity-manticore-episode-1.json.gz').read_bytes()))['traces']
        trace=traces[0];self.assertTrue(trace['spiked'])
        state=dict(trace['before'],records=dict(trace['before']['records']))
        # Component evidence has no live merchant HWND; queued-session inputs
        # use the existing closed-window sentinel, never an invented shop state.
        host_data=bytearray.fromhex(state['data']);struct.pack_into('<H',host_data,0x5ae,0xffff)
        state['data']=host_data.hex()
        before=bytes.fromhex(state['data']);actor=bytes.fromhex(state['records'][str(trace['actor'])])
        self.assertEqual(actor[1],55);self.assertEqual(struct.unpack_from('<H',before,0xb6)[0],1)
        counter=struct.unpack_from('<H',actor,30)[0];self.assertGreater(counter,0)
        # Observe the original import's far return without changing its result,
        # replacing its caller or invoking another native routine from the hook.
        machines=[];original_run_path=turn_driver.runpy.run_path
        def observe_machine(path,*args,**kwargs):
            env=original_run_path(path,*args,**kwargs)
            if Path(path).name=='native_episode_one.py':
                calls=[];machines.append(calls)
                def observe(cpu,address,size,user):
                    if env['stubs'].get(address)==(3,124):
                        sp=cpu.reg_read(UC_X86_REG_SP)
                        ip,cs=struct.unpack('<2H',cpu.mem_read(0xd0000+sp,4))
                        calls.append((cs==env['segments'][20]['address']>>4,ip))
                env['cpu'].hook_add(UC_HOOK_CODE,observe)
            return env
        request=dict(operation='queued-movement',state=state,input=dict(action=5,
            animationClockCentiseconds=list(range(0,102400,100))))
        with patch.object(turn_driver.runpy,'run_path',observe_machine):
            native,managed=self.compare_movement_with_declared_paint_host(request)
        self.assertEqual(machines[-1],[(True,0x1ce4)],'Actual10a0:1cdf UpdateWindow must execute, not a component-only spike callback')
        self.assertEqual(len(native['nativePaintEvents']),1)
        self.assertEqual(native['nativePaintEvents'],managed['nativePaintEvents'])
        after=bytes.fromhex(native['state']['records'][str(trace['actor'])])
        self.assertEqual(after[11]&1,1);self.assertEqual(struct.unpack_from('<H',after,30)[0],counter-1)
        self.assertTrue(any('tailspikes' in message for message in native['messages']))
        self.assertGreater(len(native['randomDraws']),0)

    def test_run_paint_host_dirty_region_tracks_clipping_and_exposed_strips(self):
        host=turn_driver.Win16PaintRegion(dict(clientRect=[0,0,192,384],dirtyRects=[]))
        self.assertIsNone(host.bounds(1))
        host.scroll(1,-32,0)
        self.assertEqual(host.bounds(1),[160,0,192,384])
        host.invalidate(1,[-32,32,64,64])
        self.assertEqual(host.bounds(1),[0,0,192,384])
        host.dirty[1]=[];host.scroll(1,0,32)
        self.assertEqual(host.bounds(1),[0,0,192,32])
        host.invalidate(1,None)
        self.assertEqual(host.bounds(1),[0,0,192,384])
        host.dirty[1]=[];host.scroll(1,0,0)
        self.assertIsNone(host.bounds(1))
        pending=turn_driver.Win16PaintRegion(dict(clientRect=[0,0,192,384],
            dirtyRects=[[0,32,16,48],[100,100,120,120],[180,200,192,220]]))
        pending.scroll(1,-32,16)
        self.assertEqual(pending.regions(1),[[68,116,88,136],[148,216,160,236],
                                            [160,0,192,384],[0,0,192,16]])
        self.assertEqual(pending.bounds(1),[0,0,192,384])
        self.assertEqual(exact_rectangle_union([[0,0,10,10],[2,2,4,4],[0,0,10,10]]),
                         exact_rectangle_union([[0,0,10,10]]))
        self.assertNotEqual(exact_rectangle_union([[0,0,4,10],[6,0,10,10]]),
                            exact_rectangle_union([[0,0,10,10]]))

    def test_normal_paint_actual_native_registered_and_unregistered_actor_seen_writes(self):
        with gzip.open(ROOT/'analysis/recovery/episode-1-global-cache-arena-regression.json.gz','rt') as stream:
            source=json.load(stream)['state']
        original=bytes.fromhex(source['data']);data=bytearray(original);records=dict(source['records'])
        data[0xce2:0xce2+64*64*3]=bytes(64*64*3)
        for y in range(12):
            for x in range(12):
                off=0xce2+(y*64+x)*3;data[off:off+3]=bytes((2,2,0))
        registry=struct.unpack_from('<H',data,0x4eba)[0]
        registry_raw=bytearray.fromhex(records[str(registry)])
        actors=struct.unpack_from('<3H',registry_raw,4)
        for actor,(x,y,seen) in zip(actors,((7,4,0),(1,4,1),(8,4,0))):
            raw=bytearray.fromhex(records[str(actor)]);old_y,old_x=raw[22:24]
            descriptor=original[0xce4+(old_y*64+old_x)*3];self.assertNotEqual(descriptor,0)
            raw[22:24]=bytes((y,x));raw[11]=(raw[11]&254)|seen;raw[10]|=1;raw[21]=4
            records[str(actor)]=raw.hex()
            off=0xce2+(y*64+x)*3;data[off:off+3]=bytes((2,2,descriptor))
        # The third existing map actor deliberately is NOT registered: native
        # tile traversal must find it, independently of1106's registry loop.
        struct.pack_into('<H',registry_raw,0,2);records[str(registry)]=registry_raw.hex()
        data[0x4d1c:0x4d1e]=bytes((5,7))
        struct.pack_into('<HH',data,0x480,12,12)
        for offset,value in ((0x495e,6),(0x4d68,12),(0x3d84,4),(0x4be8,0),(0x4dde,10),(0x3cf6,12),
                             (0x413c,0x7777),(0x413e,0x7778)):
            struct.pack_into('<H',data,offset,value)
        state=dict(source,data=data.hex(),records=records)
        for name,rects,unregistered in (('empty',[],0),('full',[[0,0,192,384]],1),('strip',[[96,96,160,160]],1),
                                      ('brush-reset',[[0,0,192,384]],1),('post-paint-dirty',[[0,0,192,384]],1)):
            with self.subTest(region=name):
                prepared=state
                if name=='brush-reset':
                    changed=bytearray(data);struct.pack_into('<H',changed,0x5b4,1)
                    prepared=dict(state,data=changed.hex())
                if name=='post-paint-dirty':
                    changed=bytearray(data);moved=dict(records)
                    raw=bytearray.fromhex(moved[str(actors[1])]);raw[22:24]=bytes((10,5));moved[str(actors[1])]=raw.hex()
                    old=0xce2+(4*64+1)*3;new=0xce2+(10*64+5)*3
                    changed[new:new+3]=changed[old:old+3];changed[old:old+3]=bytes((2,2,0))
                    prepared=dict(state,data=changed.hex(),records=moved)
                request=dict(operation='normal-paint',state=prepared,input={},
                    paintContext=dict(clientRect=[0,0,192,384],dirtyRects=rects))
                native,managed=self.compare(request)
                self.assertEqual(native['nativePaintEvents'],managed['nativePaintEvents'])
                self.assertEqual(native['randomDraws'],[])
                self.assertEqual(native['messages'],[])
                expected_data=bytearray.fromhex(prepared['data']);struct.pack_into('<H',expected_data,0x5b4,0)
                self.assertEqual(native['state']['data'][:0x6000*2],expected_data[:0x6000].hex())
                self.assertEqual(native['state']['nextHandle'],state['nextHandle'])
                self.assertEqual(native['state'].get('levelCaches'),state.get('levelCaches'))
                expected=dict(prepared['records'])
                for actor,seen in zip(actors,(1,0,unregistered)):
                    raw=bytearray.fromhex(expected[str(actor)]);raw[11]=(raw[11]&254)|seen
                    expected[str(actor)]=raw.hex()
                self.assertEqual(native['state']['records'],expected)
                self.assertEqual(native['paintContract']['dispatch'],'raw-WM_PAINT-even-empty-rcPaint')
                self.assertIn('10a0:0ddb',native['nativePaintSeenSites'])
                self.assertIn('10a0:11ce',native['nativePaintSeenSites'])
                if unregistered:self.assertIn('10a0:0a04',native['nativePaintSeenSites'])
                if name=='post-paint-dirty':self.assertEqual(native['nativePaintPendingRegions'],{'0':[[32,320,64,352]]})

    def test_run_scroll_paint_refuses_atomically_at_native_update_window(self):
        with gzip.open(ROOT/'analysis/recovery/episode-1-global-cache-arena-regression.json.gz','rt') as stream:source=json.load(stream)['state']
        state=dict(source,records=dict(source['records']));data=bytearray.fromhex(state['data'])
        data[0xce2:0xce2+64*64*3]=bytes(64*64*3);data[0x4d1c:0x4d1e]=bytes((5,5))
        struct.pack_into('<HH',data,0x480,12,12);struct.pack_into('<H',data,0x5ae,65535)
        for x in range(1,11):off=0xce2+(5*64+x)*3;data[off]=2;data[off+1]=6
        for offset,value in ((0x495e,6),(0x4d68,12),(0x3d84,0),(0x4be8,0),(0x4dde,6),(0x3cf6,12),(0x336,0),(0x334,0),(0x33a,3),(0x338,6)):
            struct.pack_into('<H',data,offset,value)
        state['data']=data.hex();request=dict(operation='player-run',state=state,input=dict(action=3))
        native=step(request)
        self.assertGreater(native['nativeUpdateWindowCalls'],0,'Original scrolling input must reach1040:0392, not be silently changed to nonscrolling')
        self.assertEqual(bytes.fromhex(native['state']['data'])[0x4d1d],10)
        # Native UpdateWindow currently has a headless shim: this is a positive caller
        # branch control, NOT an oracle for the missing actual WM_PAINT seen writes.
        managed=self.managed_step(request)
        self.assertIn('Native10a0:03aa',managed['unsupported'])
        self.assertEqual(managed['state']['data'],state['data']);self.assertEqual(managed['state']['records'],state['records'])
        self.assertEqual(managed['randomDraws'],[])

        # SAME gameplay state, separately binding valid host HWND/cached DCs in
        # BEFORE state. LiteralUpdateWindow(NULL) is not an actual paint proof.
        host_data=bytearray(data)
        for offset,value in ((0x4eae,0x1234),(0x413c,0x7777),(0x413e,0x7778)):
            struct.pack_into('<H',host_data,offset,value)
        host_request=dict(request,state=dict(state,data=host_data.hex()))
        headless_host=step(host_request)
        painted=step(dict(host_request,paintContext=dict(clientRect=[0,0,192,384],dirtyRects=[])))
        self.assertTrue(painted['nativePaintEvents'])
        self.assertEqual(painted['randomDraws'],headless_host['randomDraws'])
        self.assertEqual(painted['state']['records'],headless_host['state']['records'])
        self.assertEqual(painted['state']['data'][:0x6000*2],headless_host['state']['data'][:0x6000*2])
        with self.assertRaisesRegex(ValueError,'UpdateWindow\\(NULL\\)'):
            step(dict(request,paintContext=dict(clientRect=[0,0,192,384],dirtyRects=[])))
        with self.assertRaisesRegex(ValueError,'UpdateWindow\\(NULL\\)'):
            step(dict(request,operation='turn',input=dict(elapsed=0,stop=False),
                paintContext=dict(clientRect=[0,0,192,384],dirtyRects=[])))
        with self.assertRaisesRegex(ValueError,'paintContext is supported only'):
            step(dict(request,operation='random',input=dict(limit=2),
                paintContext=dict(clientRect=[0,0,192,384],dirtyRects=[])))

    def test_normal_paint_original_fixed_building_used_flags(self):
        state=step(dict(operation='construct-fixed-state',input=dict(attributes=[60,60,60,50],difficulty=0,
            seed=0x12345678,area=0,entry=0,localDateTime='1993-08-07T14:22:09Z')))['state']
        data=bytearray.fromhex(state['data']);data[0x4104:0x4124]=bytes([170])*32
        for offset,value in ((0x5b4,1),(0x413c,0x7777),(0x413e,0x7778)):
            struct.pack_into('<H',data,offset,value)
        prepared=dict(state,data=data.hex())
        native,managed=self.compare(dict(operation='normal-paint',state=prepared,input={},
            paintContext=dict(clientRect=[0,0,864,896],dirtyRects=[[0,0,864,896]])))
        expected=bytearray(data);struct.pack_into('<H',expected,0x5b4,0)
        expected[0x4104:0x4124]=struct.pack('<16H',*([1]*8+[0]*8))
        self.assertEqual(native['state']['data'][:0x6000*2],expected[:0x6000].hex())
        self.assertEqual(native['state']['records'],prepared['records'])
        self.assertEqual(native['state']['levelCaches'],prepared['levelCaches'])
        self.assertEqual(native['randomDraws'],[]);self.assertEqual(native['messages'],[])
        self.assertEqual(native['nativePaintEvents'],managed['nativePaintEvents'])

    def test_normal_paint_terrain_brush_latch_is_explicit_render_only_diagnostic(self):
        with gzip.open(ROOT/'analysis/recovery/episode-1-global-cache-arena-regression.json.gz','rt') as stream:
            source=json.load(stream)['state']
        records=dict(source['records']);data=bytearray.fromhex(source['data'])
        registry=str(struct.unpack_from('<H',data,0x4eba)[0]);raw=bytearray.fromhex(records[registry])
        struct.pack_into('<H',raw,0,0);records[registry]=raw.hex()
        for offset,value in ((0x495e,2),(0x4d68,1),(0x3d84,0),(0x4be8,0),(0x4dde,2),(0x3cf6,1),
                             (0x4eae,0x1234),(0x413c,0x7777),(0x413e,0x7778)):
            struct.pack_into('<H',data,offset,value)
        for brush in (3,4,5):struct.pack_into('<H',data,0x3cfe+brush*2,0x8000+brush)
        # Shipped terrain definitions select all eight original23a6 branches.
        # Order changes05b4, whose sole read gates brush-origin reset before GDI.
        for terrain in (132,134,136,138,144,146,148,150):
            for order in ((terrain,),(terrain,2),(2,terrain)):
                with self.subTest(terrain=terrain,order=order):
                    prepared=bytearray(data)
                    for x,tile in enumerate(order):
                        offset=0xce2+x*3;prepared[offset:offset+3]=bytes((tile,2,0))
                    state=dict(source,data=prepared.hex(),records=records)
                    native,managed=self.compare(dict(operation='normal-paint',state=state,input={},
                        paintContext=dict(clientRect=[0,0,64,32],dirtyRects=[[0,0,len(order)*32,32]])))
                    latch=struct.unpack_from('<H',bytes.fromhex(native['state']['data']),0x5b4)[0]
                    self.assertEqual(latch,int(order[-1]!=2))
                    self.assertEqual(native['state']['records'],records)
                    self.assertEqual(native['randomDraws'],[]);self.assertEqual(native['messages'],[])
                    self.assertEqual(native['nativePaintEvents'],managed['nativePaintEvents'])
                    self.assertEqual([(r['start'],r['endExclusive']) for r in native['paintContract']['tierCDataRanges']],[(0x5b4,0x5b6)])

    def test_whole_run_actual_paint_repeated_scroll_and_subsequent_actor_update(self):
        with gzip.open(ROOT/'analysis/recovery/episode-1-global-cache-arena-regression.json.gz','rt') as stream:
            source=json.load(stream)['state']
        original=bytes.fromhex(source['data']);data=bytearray(original);records=dict(source['records'])
        data[0xce2:0xce2+64*64*3]=bytes(64*64*3)
        for y in range(1,11):
            for x in range(1,19):
                offset=0xce2+(y*64+x)*3;data[offset:offset+3]=bytes((2,6 if y==5 else 2,0))
        data[0x4d1c:0x4d1e]=bytes((5,5));struct.pack_into('<HH',data,0x480,12,20)
        for offset,value in ((0x5ae,65535),(0x4d20,0),(0x495e,6),(0x4d68,12),(0x3d84,0),(0x4be8,0),
                             (0x4dde,6),(0x3cf6,12),(0x336,0),(0x334,0),(0x33a,3),(0x338,6),
                             (0x4eae,0x1234),(0x413c,0x7777),(0x413e,0x7778)):
            struct.pack_into('<H',data,offset,value)
        struct.pack_into('<4H',data,0x4cfc,1000,1000,100,100)
        registry=str(struct.unpack_from('<H',data,0x4eba)[0]);reg=bytearray.fromhex(records[registry])
        actors=struct.unpack_from('<3H',reg,4);struct.pack_into('<H',reg,0,2);records[registry]=reg.hex()
        clock=struct.unpack_from('<I',data,0x3cfa)[0]
        for actor,(x,y,seen) in zip(actors,((17,4,0),(5,10,1),(16,4,0))):
            raw=bytearray.fromhex(records[str(actor)]);old_y,old_x=raw[22:24]
            descriptor=original[0xce4+(old_y*64+old_x)*3];self.assertNotEqual(descriptor,0)
            raw[22:24]=bytes((y,x));raw[11]=(raw[11]&254)|seen;raw[10]|=1;raw[21]=4
            struct.pack_into('<I',raw,14,clock+10000);records[str(actor)]=raw.hex()
            offset=0xce2+(y*64+x)*3;data[offset:offset+3]=bytes((2,2,descriptor))
        state=dict(source,data=data.hex(),records=records)
        native,managed=self.compare(dict(operation='player-run',state=state,input=dict(action=3),
            paintContext=dict(clientRect=[0,0,192,384],dirtyRects=[[100,100,120,120],[0,32,16,48]])))
        self.assertEqual(native['nativePaintEvents'],managed['nativePaintEvents'])
        self.assertEqual(native['nativePaintPendingRegions'],managed['nativePaintPendingRegions'])
        self.assertEqual([event['viewport'] for event in native['nativePaintEvents']],[[4,0],[8,0],[12,0]])
        self.assertEqual([bytes.fromhex(native['state']['records'][str(h)])[11]&1 for h in actors],[1,0,1])
        self.assertIn('10a0:11ce',native['nativePaintSeenSites'])
        self.assertEqual(native['randomDraws'],[])
        after=bytes.fromhex(native['state']['data']);self.assertEqual(after[0x4d1c:0x4d1e],bytes((5,18)))
        self.assertTrue(native['nativePaintPendingRegions'])
        # Continue the SAME actual output to the existing actors' due boundary.
        # Original1418 reads the seen bits produced by paint while refreshing AI.
        deadline=struct.unpack_from('<I',bytes.fromhex(native['state']['records'][str(actors[0])]),14)[0]
        elapsed=deadline-struct.unpack_from('<I',after,0x3cfa)[0]+1
        following,_=self.compare(dict(operation='turn',state=native['state'],input=dict(elapsed=elapsed,stop=False)))
        self.assertEqual(following['nativeActorRefreshCalls'],2)
        self.assertGreater(following['nativeInvalidationCalls'],0)
        self.assertEqual(len(following['randomDraws']),1)
        self.assertEqual(bytes.fromhex(following['state']['records'][str(actors[0])])[11]&1,1)
        for choices in ([],[0]):
            with self.subTest(spellChoices=choices):
                leveling=bytearray(data)
                struct.pack_into('<H',leveling,0x4d04,1);struct.pack_into('<II',leveling,0x4d06,0,0)
                struct.pack_into('<10h',leveling,0x81c,*([-1]*10));leveling[0x4c56:0x4c59]=bytes((11,4,9))
                struct.pack_into('<5H',leveling,0x4de0,1,103,0,0,0)
                paused,resumed=self.compare(dict(operation='player-run',state=dict(state,data=leveling.hex()),
                    input=dict(action=3,spellChoices=choices),
                    paintContext=dict(clientRect=[0,0,192,384],dirtyRects=[[100,100,120,120],[0,32,16,48]])))
                self.assertEqual(paused['nativePaintEvents'],resumed['nativePaintEvents'])
                self.assertEqual(paused['nativePaintPendingRegions'],resumed['nativePaintPendingRegions'])
                self.assertEqual(paused['pendingSpellChoice'],resumed['pendingSpellChoice'])
                self.assertEqual(len(paused['randomDraws']),2)
                if choices:
                    self.assertIsNone(paused['pendingSpellChoice'])
                    self.assertEqual([event['viewport'] for event in paused['nativePaintEvents']],[[4,0],[8,0],[12,0]])
                    self.assertEqual(bytes.fromhex(paused['state']['data'])[0x4d1c:0x4d1e],bytes((5,18)))
                else:
                    self.assertEqual(paused['pendingSpellChoice']['level'],2)
                    self.assertEqual(paused['nativePaintEvents'],[])
                    self.assertEqual(bytes.fromhex(paused['state']['data'])[0x4d1c:0x4d1e],bytes((5,6)))

    def test_free_hand_whole_native_command(self):
        with gzip.open(ROOT/'evidence/ghidra/floor-pickup-episode-1.json.gz','rt') as stream:
            traces=json.load(stream)['traces']
        for index,trace in enumerate(traces[:12]):
            for branch in ('ordinary','occupied','empty','capacity'):
                with self.subTest(index=index,branch=branch):
                    state=dict(trace['before'],records=dict(trace['before']['records']),nextHandle=max(map(int,trace['before']['records']))+2)
                    data=bytearray.fromhex(state['data']);struct.pack_into('<H',data,0x5ae,65535)
                    player=str(struct.unpack_from('<H',data,0x4dea)[0]);raw=bytearray.fromhex(state['records'][player])
                    if branch=='occupied':
                        handle=struct.unpack_from('<H',raw,53)[0]
                        self.assertNotEqual(handle,0)
                        struct.pack_into('<H',raw,53,0);struct.pack_into('<H',raw,78,handle)
                    if branch=='capacity':raw[20:24]=bytes(4)
                    if branch=='empty':data[0xce4+(data[0x4d1c]*64+data[0x4d1d])*3]=0
                    state['records'][player]=raw.hex();state['data']=data.hex()
                    native,managed=self.compare(dict(operation='free-hand',state=state,input={}),logical_heap_handles=True)
                    self.assertEqual(native['randomDraws'],[])
                    self.assertEqual(native['state']['records'],managed['state']['records'])
                    self.assertEqual(native['state']['data'][0x3cfa*2:0x3cfe*2],state['data'][0x3cfa*2:0x3cfe*2])

    def test_public_whole_bag_item_drop_matches_native_floor_and_due_turns(self):
        with gzip.open(ROOT/'evidence/ghidra/player-two-handed-sword-episode-1.json.gz','rt') as stream:
            traces=json.load(stream)['itemDrops']
        deaths=0
        for trace in traces:
            for low_health in (False,True):
                with self.subTest(floor=trace['name'],lowHealth=low_health):
                    state=dict(trace['before'],records=dict(trace['before']['records']))
                    data=bytearray.fromhex(state['data']);struct.pack_into('<H',data,0x5ae,65535)
                    if low_health:struct.pack_into('<H',data,0x4cfc,1)
                    state['data']=data.hex()
                    native,managed=self.compare(dict(operation='item-drop',state=state,input=dict(handle=trace['item'])),
                        logical_heap_handles=True)
                    self.assertEqual(native['state']['records'],managed['state']['records'])
                    self.assertTrue(native['randomDraws'])
                    deaths+=bytes.fromhex(native['state']['data'])[0x4eb6]==4
            state=dict(trace['before'],records=dict(trace['before']['records']))
            data=bytearray.fromhex(state['data']);struct.pack_into('<H',data,0x5ae,65535);state['data']=data.hex()
            created=step(dict(operation='item-factory',state=state,
                input=dict(kind=16,subtype=1,mode=64,depth=3,attachToBag=True)))
            self.compare(dict(operation='item-drop',state=created['state'],input=dict(handle=created['result'])),
                logical_heap_handles=True)
        self.assertGreater(deaths,0,'Due-actor low-health branch must exercise a matched death')

    def test_projectiles_dispatch_unique_hrungnir_story_before_damage_and_death(self):
        with gzip.open(ROOT / 'evidence/ghidra/cold-ball-effect-episode-1.json.gz', 'rt') as stream:
            trace=next(case for case in json.load(stream)['primaryTraces'] if case['species']==74)
        for index,splash in ((3,False),(7,False),(15,False),(16,False),(13,False),(28,False),(29,False),
                             (13,True),(28,True),(29,True)):
            for angry,seen,health in ((False,False,1000),(False,True,1000),(True,False,1000),(False,False,1)):
                with self.subTest(index=index,splash=splash,angry=angry,seen=seen,health=health):
                    state=dict(trace['before'],records=dict(trace['before']['records']))
                    data=bytearray.fromhex(state['data'])
                    actor=trace['actor'];entity=bytearray.fromhex(state['records'][str(actor)])
                    entity[0]=16;entity[10]=(entity[10]&0x7f)|(128 if angry else 0)
                    struct.pack_into('<HH',entity,2,health,1000)
                    state['records'][str(actor)]=entity.hex()
                    struct.pack_into('<H',data,0x96,20);data[0x4d35]=int(seen);data[0x4d38]=0
                    data[0x63e+index*12]=3
                    struct.pack_into('<4H',data,0x4cfc,1000,1000,1000,1000)
                    struct.pack_into('<H',data,0x4d04,29);struct.pack_into('<H',data,0xb6,0)
                    struct.pack_into('<H',data,0x5ae,0xffff)
                    struct.pack_into('<HH',data,0x412c,struct.unpack_from('<H',data,0x482)[0]*32,struct.unpack_from('<H',data,0x480)[0]*32)
                    state.update(data=data.hex(),nextHandle=max(map(int,state['records']))+2)
                    operation={3:'spell-magic-arrow',13:'spell-cold-ball',28:'spell-fireball',29:'spell-ball-lightning'}.get(index,'spell-magic-arrow')
                    target=[trace['target'][0]-1,trace['target'][1]] if splash else trace['target']
                    # The shared item dispatcher permits all projectile indices through their original tables.
                    if index in (7,15,16):
                        subtype={7:9,15:14,16:10}[index]
                        handle=state['nextHandle']
                        state=step(dict(operation='item-factory',state=state,input=dict(kind=3,subtype=subtype,mode=64,depth=10,attachToBag=True)))['state']
                        operation='item-use'
                        inputs=dict(handle=handle,target=target)
                    else:inputs=dict(target=target)
                    inputs['animationClockCentiseconds']=list(range(0,102400,100))
                    # Existing Tier C stock-GDI selection latch; no story/gameplay bytes excluded.
                    native,managed=self.compare(dict(operation=operation,state=state,input=inputs),
                        logical_heap_handles=True,allowed_data_differences={0x4142})
                    pages=[page['page'] for page in native['storyPages']]
                    self.assertEqual(7 in pages,not angry and not seen)
                    self.assertEqual(bytes.fromhex(managed['state']['data'])[0x4d35],int(seen or not angry))
                    self.assertEqual(managed['storyPage'],7 if not angry and not seen else 10 if health==1 else None)
                    if health==1:
                        self.assertIn(10,pages)
                        self.assertEqual(bytes.fromhex(managed['state']['data'])[0x4d38],1)

    def test_item_use_uses_supplied_animation_clock_samples(self):
        state = step(dict(operation='construct-dungeon', input=dict(seed=0x0c0ffee0, floor=3,
                     difficulty=0, attributes=[46, 46, 46, 46], purchases=0)))['state']
        data = bytearray.fromhex(state['data'])
        player = struct.unpack_from('<H', data, 0x4dea)[0]
        player_record = bytearray.fromhex(state['records'][str(player)])
        bag = struct.unpack_from('<H', player_record, 43 + 13 * 5)[0]
        bag_record = bytearray.fromhex(state['records'][str(bag)])
        count = struct.unpack_from('<H', bag_record, 36)[0]
        handle = state['nextHandle']
        item = bytes.fromhex('01029001000000005402110064100000140008000000')
        struct.pack_into('<H', bag_record, 43 + count * 5, handle)
        struct.pack_into('<H', bag_record, 36, count + 1)
        state['records'][str(bag)] = bag_record.hex()
        state['records'][str(handle)] = item.hex()
        state['nextHandle'] = handle + 2
        data[0xb6] = 1
        struct.pack_into('<H', data, 0x4cfc, 1)
        state['data'] = data.hex()
        self.compare(dict(operation='item-use', input={'handle': handle,
                          'animationClockCentiseconds': [1000, 999, 1100]}, state=state),
                     logical_heap_handles=True)

    def test_item_use_neutralizes_poison_through_native_step_driver(self):
        state=step(dict(operation='construct-dungeon', input=dict(seed=0x0c0ffee0, floor=3,
                     difficulty=0, attributes=[46, 46, 46, 46], purchases=0)))['state']
        data=bytearray.fromhex(state['data'])
        player=struct.unpack_from('<H',data,0x4dea)[0]
        player_record=bytearray.fromhex(state['records'][str(player)])
        bag=struct.unpack_from('<H',player_record,43+13*5)[0]
        bag_record=bytearray.fromhex(state['records'][str(bag)])
        count=struct.unpack_from('<H',bag_record,36)[0]
        handle=state['nextHandle']
        item=bytes.fromhex('010bdc05000000005402110078100000010000000000')
        struct.pack_into('<H',bag_record,43+count*5,handle)
        struct.pack_into('<H',bag_record,36,count+1)
        state['records'][str(bag)]=bag_record.hex();state['records'][str(handle)]=item.hex()
        state['nextHandle']=handle+2;data[0xb6]=1;state['data']=data.hex()
        native,managed=self.compare(dict(operation='item-use',input={'handle':handle,
            'animationClockCentiseconds':[1000,999,1100]},state=state),logical_heap_handles=True)
        self.assertEqual(native['messages'],['Your body feels purged of toxins'])
        self.assertEqual(native['state']['records'],managed['state']['records'])

    def test_campaign_healing_item_filter_matches_native_factory_records(self):
        with gzip.open(ROOT / 'evidence/ghidra/healing-item-use-episode-1.json.gz', 'rt') as stream:
            traces = json.load(stream)['traces']
        healing = {(1, 2), (1, 10), (1, 16), (1, 27), (2, 5), (2, 31)}
        checked = set()
        for trace in traces:
            item = (trace['kind'], trace['subtype'])
            if item in healing:
                self.assertTrue(is_synchronous_healing_item(bytes.fromhex(trace['itemHex'])), item)
                checked.add(item)
        self.assertEqual(checked, healing)
        water = next(trace for trace in traces if (trace['kind'], trace['subtype']) == (1, 0))
        self.assertFalse(is_synchronous_healing_item(bytes.fromhex(water['itemHex'])))

    def test_campaign_poison_cure_filter_matches_native_records(self):
        potion=bytes.fromhex('010bdc05000000005402110078100000010000000000')
        scroll=bytes.fromhex('020fdc05000000005402110078100000000000000000')
        self.assertTrue(is_cure_poison_item(potion))
        self.assertTrue(is_cure_poison_item(scroll))
        for item in (potion,scroll):
            identified=bytearray(item);identified[9]^=2
            self.assertTrue(is_cure_poison_item(identified))
            changed=bytearray(item);changed[8]^=1
            self.assertFalse(is_cure_poison_item(changed))

    def test_application_save_state_can_be_differentially_stepped(self):
        save = (ROOT / 'evidence/ghidra/application-save-generated-level14-episode-1.bin').read_bytes()
        restored = self.managed_step({'operation': 'application-save-state',
                                      'input': {'save': base64.b64encode(save).decode('ascii')}})
        self.assertTrue(restored['state'].get('levelCaches', {}).get('memory') or
                        restored['state'].get('levelCaches', {}).get('disk'),
                        'Application-save state export omitted its cached floors')
        request = {'operation': 'queued-movement', 'input': {'action': 1}, 'state': restored['state']}
        native, managed = self.compare(request)
        self.assertEqual(native['state'].get('levelCaches'), managed['state'].get('levelCaches'))

    def test_level_nineteen_stair_populates_hrungnir_from_original_save(self):
        save = (ROOT / 'evidence/ghidra/application-save-generated-level19-episode-1.bin').read_bytes()
        restored = self.managed_step({'operation': 'application-save-state',
                                      'input': {'save': base64.b64encode(save).decode('ascii')}})
        state = restored['state']
        data = bytearray.fromhex(state['data'])
        floor = struct.unpack_from('<H', data, 0x96)[0]
        self.assertEqual(floor, 19)
        metadata = 0x3d86 + floor * 36
        down_stairs = [data[metadata + 12 + connection * 4:metadata + 16 + connection * 4]
                       for connection in range(4)
                       if data[metadata + 14 + connection * 4] == 20]
        self.assertTrue(down_stairs)
        y, x, destination, _ = down_stairs[0]
        self.assertEqual(destination, 20)
        self.assertEqual(data[0xce2 + (y * 64 + x) * 3], 0x13)
        data[0x4d1c:0x4d20] = bytes((y, x, y, x))
        request = {'operation': 'queued-movement', 'input': {'action': 10},
                   'state': dict(state, data=data.hex())}
        native, managed = self.compare(request, logical_heap_handles=True)
        self.assertGreater(len(native['randomDraws']), 0)
        for result in (native, managed):
            after = bytes.fromhex(result['state']['data'])
            self.assertEqual(struct.unpack_from('<H', after, 0x96)[0], 20)
            records = {int(handle): bytes.fromhex(raw) for handle, raw in result['state']['records'].items()}
            species = []
            for index in range(1, 256):
                object_handle = struct.unpack_from('<H', after, 0x4960 + index * 2)[0]
                if object_handle:
                    actor_handle = struct.unpack_from('<H', records[object_handle])[0]
                    if actor_handle:
                        species.append(records[actor_handle][1])
            self.assertEqual(len(species), 15)
            self.assertEqual(species.count(74), 1)

    def test_native_global_cache_arena_reuses_freed_ranges(self):
        # Branch: level16-to-17 stair after 17 cached floors fragmented the emulated arena.
        with gzip.open(ROOT / 'analysis/recovery/episode-1-global-cache-arena-regression.json.gz', 'rt') as stream:
            request = json.load(stream)
        native, managed = self.compare(request, logical_heap_handles=True)
        self.assertEqual(bytes.fromhex(native['state']['data'])[0x96], 17)
        self.assertEqual(bytes.fromhex(managed['state']['data'])[0x96], 17)

    def test_native_fixed_state_constructor_initializes_before_all_fixed_worlds(self):
        for attributes in ([20,20,20,70],[45,45,45,45],[72,72,66,20]):
            for difficulty in range(4):
                for area in (0,1,2,7,8,9,21):
                    with self.subTest(attributes=attributes,difficulty=difficulty,area=area):
                        request=dict(operation='construct-fixed-state',input=dict(attributes=attributes,difficulty=difficulty,
                            seed=0x12345678,area=area,entry=0,localDateTime='1993-08-07T14:22:09+00:00'))
                        native=step(request);state=native['state'];data=bytes.fromhex(state['data'])
                        self.assertEqual(list(data[0x4cec:0x4cf0]),attributes)
                        self.assertEqual(struct.unpack_from('<H',data,0x4c60)[0],difficulty)
                        self.assertEqual(struct.unpack_from('<H',data,0x96)[0],area)
                        self.assertEqual(data[0x4eb6],0)  # Original partial startup has not activated the phase1 input loop.
                        if native['randomDraws']:
                            self.assertEqual(native['randomDraws'][0]['before'],0x12345678)
                            expected_seed=native['randomDraws'][-1]['after']
                        else:expected_seed=0x12345678
                        self.assertEqual(struct.unpack_from('<I',data,0x4eb2)[0],expected_seed)
                        player=struct.unpack_from('<H',data,0x4dea)[0]
                        self.assertIn(str(player),state['records'])
                        table=struct.unpack_from('<256H',data,0x4960)
                        self.assertTrue(any(table[1:]))
                        for handle in table[1:]:
                            if handle:self.assertEqual(len(bytes.fromhex(state['records'][str(handle)])),8)
                        self.assertFalse(native['oracleContract']['wholeNativeCommand'])
                        self.assertTrue(native['oracleContract']['attributesAppliedBeforeInitialization'])
                        # One repeated source per fixed family proves deterministic
                        # full-state/ownership export without any accepted-state patch.
                        if attributes==[45]*4 and difficulty==1:
                            again=step(request)
                            self.assertEqual(native,again)

        with self.assertRaisesRegex(ValueError,'explicit clock offset'):
            step(dict(operation='construct-fixed-state',input=dict(attributes=[45]*4,difficulty=1,
                seed=0x12345678,area=0,entry=0,localDateTime='1993-08-07T14:22:09')))

    def test_public_wait_matches_native_without_movement_speed_scaling(self):
        for difficulty in range(4):
            state=step(dict(operation='construct-fixed-state',input=dict(attributes=[45]*4,difficulty=difficulty,
                seed=0x12345678,area=0,entry=0,localDateTime='1993-08-07T14:22:09+00:00')))['state']
            for numerator,denominator in ((1,1),(25,100),(100,25)):
                with self.subTest(difficulty=difficulty,speed=(numerator,denominator)):
                    data=bytearray.fromhex(state['data']);data[0x4eb6]=1
                    struct.pack_into('<HH',data,0x4d14,denominator,numerator)
                    before=struct.unpack_from('<I',data,0x3cfa)[0]
                    native,managed=self.compare(dict(operation='player-wait',state=dict(state,data=data.hex()),input=dict(action=40)))
                    after=bytes.fromhex(native['state']['data'])
                    self.assertEqual(struct.unpack_from('<I',after,0x3cfa)[0]-before,50)
                    self.assertEqual(after[0x4d1c:0x4d1e],data[0x4d1c:0x4d1e])

        with gzip.open(ROOT / 'analysis/recovery/episode-1-health-rest-interrupt-after-heal.json.gz', 'rt') as stream:
            state=json.load(stream)['request']['state']
        for attempt in range(3):
            native,managed=self.compare(dict(operation='player-wait',state=state,input=dict(action=40)))
            state=native['state']

    def test_search_reports_scheduler_abort_when_fresh_rune_expires(self):
        state=step(dict(operation='construct-fixed-state',input=dict(attributes=[45]*4,difficulty=1,
            seed=0x12345678,area=0,entry=0,localDateTime='1993-08-07T14:22:09+00:00')))['state']
        # The constructor intentionally stops before startup's phase1 input loop;
        # declare that ordinary development caller context, without rewriting Rune.
        data=bytearray.fromhex(state['data']);data[0x4eb6]=1;state=dict(state,data=data.hex())
        state=step(dict(operation='rune-begin',state=state,input={}))['state']
        expired=False
        for _ in range(4):
            before=state
            native,_=self.compare(dict(operation='player-search',state=before,input=dict(action=42)),normalize_bitmap_handles=True)
            state=native['state'];after=bytes.fromhex(state['data'])
            if struct.unpack_from('<H',after,0x508)[0]==0:
                # Original1040:16aa calls0bb0(stop=1); its zero return, even at
                # the elapsed-time deadline, emits27f and skips the search scan.
                b=bytes.fromhex(before['data'])
                elapsed=max(1,600*struct.unpack_from('<H',b,0x4d16)[0]//struct.unpack_from('<H',b,0x4d14)[0])
                turn,_=self.compare(dict(operation='turn',state=before,input=dict(elapsed=elapsed,stop=True)),normalize_bitmap_handles=True)
                self.assertEqual(turn['result'],0)
                self.assertEqual(native['messages'][:-1],turn['messages'])
                self.assertIn('interrupt',native['messages'][-1].lower())
                self.assertEqual(native['randomDraws'],turn['randomDraws'])
                self.assertEqual(native['state']['data'][:0xc000],turn['state']['data'][:0xc000])
                for field in ('records','nextHandle','levelCaches'):self.assertEqual(native['state'][field],turn['state'][field])
                expired=True;break
        self.assertTrue(expired,'Fresh original126 did not expire within its ordinary Search sequence')

    def test_direct_rune_producer_uses_actual126_without_advancing_time(self):
        for area in (0,2,9,21):
            with self.subTest(area=area):
                before=step(dict(operation='construct-fixed-state',input=dict(attributes=[45]*4,difficulty=1,
                    seed=0x12345678,area=area,entry=0,localDateTime='1993-08-07T14:22:09+00:00')))['state']
                native,_=self.compare(dict(operation='rune-begin',state=before,input={}))
                a=bytes.fromhex(before['data']);b=bytes.fromhex(native['state']['data'])
                self.assertEqual(native['oracleContract']['arguments'],[0,0,0,0,0,126])
                self.assertEqual(b[0x3cfa:0x3cfe],a[0x3cfa:0x3cfe])
                self.assertEqual(struct.unpack_from('<H',b,0x96)[0],area)
                self.assertEqual(struct.unpack_from('<H',b,0x4e20)[0],127)
                self.assertEqual(b[0x508],1)
                self.assertEqual(native['state']['records'],before['records'])
                self.assertEqual(len(native['randomDraws']),1)
                self.assertEqual(native['randomDraws'][0]['bound'],2)
                self.assertTrue(native['messages'])
                self.assertEqual(native['oracleContract']['arguments'],[0,0,0,0,0,126])
                round_trip,_=self.compare(dict(operation='rune-begin',state=json.loads(json.dumps(before)),input={}))
                self.assertEqual(round_trip,native)

    def test_rune_expiry_restores_cached_floor_from_native_state(self):
        cases = (
            ('episode-1-global-cache-arena-regression.json.gz', ()),
            ('episode-1-public-level16-cave-bear-lethal-move.json.gz', range(0x0cc6, 0x0ccc)),
        )
        for source, save_scratch in cases:
            with self.subTest(source=source), gzip.open(ROOT / 'analysis/recovery' / source, 'rt') as stream:
                state = json.load(stream)['state']
                data = bytearray.fromhex(state['data'])
                self.assertEqual(struct.unpack_from('<H', data, 0x96)[0], 16)
                self.assertIn('9', state['levelCaches']['memory'])
                self.assertEqual(struct.unpack_from('<H', data, 0x4e1e)[0], 0)
                struct.pack_into('<5H', data, 0x4e1e, 1, 127, 0, 0, 0)
                data[0x508] = 1
                state = dict(state, data=data.hex())
                # DS:0cc6-0ccb is the 10b0:1c8e temporary cache writer cursor/capacity/handle;
                # DS:4140-4143 are process-local GDI scratch DC occupancy latches.
                native, managed = self.compare({'operation': 'player-expiry', 'input': {'elapsed': 10}, 'state': state},
                                               allowed_data_differences=(*save_scratch, *range(0x4140, 0x4144)),
                                               logical_heap_handles=True)
                for result in (native, managed):
                    self.assertEqual(struct.unpack_from('<H', bytes.fromhex(result['state']['data']), 0x96)[0], 9)

    def test_learned_teleport_near_candidate_and_fallback_match_native(self):
        for near_candidate, category_object in ((False, None), (True, None), (True, False), (True, True)):
            with self.subTest(near_candidate=near_candidate, category_object=category_object):
                original = self.phase_door_traces[0]['before']
                state = dict(original, records=dict(original['records']))
                data = bytearray.fromhex(state['data']); data[0x63e + 25 * 12] = 3
                struct.pack_into('<HHH', data, 0x4cfc, 1000, 100, 100)
                struct.pack_into('<H', data, 0x5ae, 0xffff); struct.pack_into('<H', data, 0xb6, 0)
                roster = struct.unpack_from('<H', data, 0x4eba)[0]
                if roster:
                    raw = bytearray.fromhex(state['records'][str(roster)]); struct.pack_into('<H', raw, 0, 0)
                    state['records'][str(roster)] = raw.hex()
                for index in range(1, 256):
                    handle = struct.unpack_from('<H', data, 0x4960 + index * 2)[0]
                    if handle:
                        raw = bytearray.fromhex(state['records'][str(handle)]); struct.pack_into('<H', raw, 0, 0)
                        state['records'][str(handle)] = raw.hex()
                data[0xce2:0x3ce2] = bytes(0x3000)
                x, y = data[0x4d1d], data[0x4d1c]
                data[0xce2 + (y * 64 + x) * 3] = 1
                if near_candidate:
                    candidate = 0xce2 + (y * 64 + x + 1) * 3
                    data[candidate] = 1 if category_object is None else 34
                    if category_object:
                        index = next(index for index in range(1, 256) if struct.unpack_from('<H', data, 0x4960 + index * 2)[0])
                        data[candidate + 2] = index
                state.update(data=data.hex(), nextHandle=max(map(int, state['records'])) + 2)
                native, managed = self.compare(dict(operation='spell-immediate', state=state, input=dict(index=25)),
                    logical_heap_handles=True, allowed_data_differences=range(0x4140, 0x4144))
                self.assertEqual(len(native['randomDraws']), 18 if near_candidate and not category_object else 4)

    def test_learned_teleport_cast_matches_native(self):
        with gzip.open(ROOT / 'analysis/recovery/episode-1-global-cache-arena-regression.json.gz', 'rt') as stream:
            deep = json.load(stream)['state']
        for source_index, original in enumerate((deep, self.phase_door_traces[0]['before'], self.phase_door_traces[8]['before'])):
            for animation, latch, mana, proceed in ((0, 0, 100, True), (0, 1, 100, True), (1, 0, 100, True),
                                                    (1, 1, 100, True), (0, 0, 0, True), (0, 0, 0, False)):
                with self.subTest(source=source_index, animation=animation, latch=latch, mana=mana, proceed=proceed):
                    state = dict(original, records=dict(original['records']))
                    state['nextHandle'] = original.get('nextHandle', max(map(int, state['records'])) + 2)
                    data = bytearray.fromhex(state['data']); data[0x63e + 25 * 12] = 3
                    struct.pack_into('<HHH', data, 0x4cfc, 1000, 100, mana)
                    struct.pack_into('<H', data, 0x5ae, 0xffff)
                    struct.pack_into('<H', data, 0xb6, animation)
                    data[0x4d1a] = (data[0x4d1a] & 0xfe) | latch
                    state['data'] = data.hex()
                    native, managed = self.compare(dict(operation='spell-immediate', state=state,
                        input=dict(index=25, proceed=proceed, realTimeAnimation=bool(animation), animationClockCentiseconds=list(range(0, 102400, 100)))),
                        logical_heap_handles=True, allowed_data_differences=range(0x4140, 0x4144))
                    after = bytes.fromhex(native['state']['data'])
                    self.assertEqual(after[0x4d1a] & 1, 0 if animation and proceed else latch)
                    if proceed: self.assertGreaterEqual(len(native['randomDraws']), 2)

    def test_rune_scroll_full_use_cached_expiry_helm_and_atomic_refusal(self):
        with gzip.open(ROOT / 'analysis/recovery/episode-1-global-cache-arena-regression.json.gz', 'rt') as stream:
            original = json.load(stream)['state']
        state = dict(original, records=dict(original['records']))
        data = bytearray.fromhex(state['data'])
        struct.pack_into('<HHH', data, 0x4cfa, 1000, 1000, 100)
        struct.pack_into('<H', data, 0x5ae, 0xffff)
        state['data'] = data.hex()
        for destination in (9, 16):
            with self.subTest(destination=destination):
                created = step(dict(operation='item-factory', state=state, input=dict(kind=2, subtype=10, depth=10, attachToBag=True)))
                source = created['state']; handle = created['result']
                self.assertEqual(bytes.fromhex(source['records'][str(handle)])[:2], bytes((2, 10)))
                native, managed = self.compare(dict(operation='item-use', state=source, input=dict(handle=handle)),
                    logical_heap_handles=True, allowed_data_differences=range(0x4140, 0x4144))
                self.assertNotIn(str(handle), native['state']['records'])
                self.assertTrue(any(draw['bound'] == 2 for draw in native['randomDraws']))
                native, managed = self.compare(dict(operation='player-expiry', state=native['state'], input=dict(elapsed=10)),
                    logical_heap_handles=True, allowed_data_differences=range(0x4140, 0x4144))
                self.assertEqual(struct.unpack_from('<H', bytes.fromhex(native['state']['data']), 0x96)[0], destination)
                state = native['state']
        created = step(dict(operation='item-factory', state=state, input=dict(kind=2, subtype=10, depth=10, attachToBag=True)))
        source = created['state']; handle = created['result']
        caches = dict(source['levelCaches'], memory=dict(source['levelCaches']['memory']))
        del caches['memory']['9']
        unresolved = dict(source, levelCaches=caches)
        # SAME missing-cache BEFORE input:126 does not inspect its future destination.
        produced,_=self.compare(dict(operation='item-use',state=unresolved,input=dict(handle=handle)),
            logical_heap_handles=True,allowed_data_differences=range(0x4140,0x4144))
        refused = self.managed_step(dict(operation='player-expiry',state=produced['state'],input=dict(elapsed=10)))
        self.assertIn('without a resolved cache payload', refused['unsupported'])
        self.assertEqual(refused['state'], produced['state'])
        self.assertEqual(refused['randomDraws'], [])
        # The native carry search descends into the bag; the Helm need not be equipped.
        created = step(dict(operation='item-factory', state=source, input=dict(kind=9, subtype=8, depth=10, attachToBag=True)))
        blocked = created['state']
        blocked = dict(blocked, levelCaches=dict(blocked['levelCaches'],
            memory={floor: payload for floor, payload in blocked['levelCaches']['memory'].items() if floor != '9'}))
        native, managed = self.compare(dict(operation='item-use', state=blocked, input=dict(handle=handle)),
            logical_heap_handles=True, allowed_data_differences=range(0x4140, 0x4144))
        self.assertNotIn(str(handle), native['state']['records'])
        self.assertNotIn(2, [draw['bound'] for draw in native['randomDraws']])  # Due actors can still draw after item use.
        self.assertEqual(struct.unpack_from('<H', bytes.fromhex(native['state']['data']), 0x96)[0], 16)

    def test_learned_rune_cast_and_cached_return_match_native(self):
        with gzip.open(ROOT / 'analysis/recovery/episode-1-global-cache-arena-regression.json.gz', 'rt') as stream:
            original = json.load(stream)['state']
        for mana, proceed, blocked in ((100, True, False), (0, True, False), (0, False, False), (100, True, True)):
            with self.subTest(mana=mana, proceed=proceed, blocked=blocked):
                state = dict(original, records=dict(original['records']))
                data = bytearray.fromhex(state['data']); data[0x63e + 26 * 12] = 3
                struct.pack_into('<HH', data, 0x4cfe, 100, mana)
                struct.pack_into('<H', data, 0x4cfc, 1000)
                struct.pack_into('<H', data, 0x4cfa, 1000)
                if blocked:
                    handle = state['nextHandle']; state['nextHandle'] += 2
                    item = bytearray(22); item[0:2] = bytes((9, 8))
                    state['records'][str(handle)] = item.hex()
                    player_handle = struct.unpack_from('<H', data, 0x4dea)[0]
                    player = bytearray.fromhex(state['records'][str(player_handle)])
                    struct.pack_into('<H', player, 43 + 12 * 5, handle)
                    state['records'][str(player_handle)] = player.hex()
                state['data'] = data.hex()
                native, managed = self.compare(dict(operation='spell-immediate', state=state,
                    input=dict(index=26, proceed=proceed)), logical_heap_handles=True,
                    allowed_data_differences=range(0x4140, 0x4144))
                if proceed and not blocked:
                    self.assertEqual(bytes.fromhex(native['state']['data'])[0x4eb6], 1)
                    unresolved = dict(managed['state'])
                    caches = dict(unresolved['levelCaches'], memory=dict(unresolved['levelCaches']['memory']))
                    del caches['memory']['9']
                    unresolved['levelCaches'] = caches
                    refused = self.managed_step(dict(operation='player-expiry', state=unresolved, input=dict(elapsed=10)))
                    self.assertIn('without a resolved cache payload', refused['unsupported'])
                    self.assertEqual(refused['state'], unresolved)
                    self.assertEqual(refused['randomDraws'], [])
                    native, managed = self.compare(dict(operation='player-expiry', state=native['state'], input=dict(elapsed=10)),
                        logical_heap_handles=True, allowed_data_differences=range(0x4140, 0x4144))
                    self.assertEqual(bytes.fromhex(native['state']['data'])[0x96], 9)
                else:
                    self.assertEqual(bytes.fromhex(native['state']['data'])[0x96], 16)

    def test_rune_expiry_returns_from_fixed_floor_to_cached_deep_floor(self):
        with gzip.open(ROOT / 'analysis/recovery/episode-1-global-cache-arena-regression.json.gz', 'rt') as stream:
            state = json.load(stream)['state']
        for destination in (9, 16):
            with self.subTest(destination=destination):
                data = bytearray.fromhex(state['data'])
                struct.pack_into('<5H', data, 0x4e1e, 1, 127, 0, 0, 0)
                data[0x508] = 1
                state = dict(state, data=data.hex())
                native, managed = self.compare(
                    {'operation': 'player-expiry', 'input': {'elapsed': 10}, 'state': state},
                    logical_heap_handles=True, allowed_data_differences=range(0x4140, 0x4144))
                for result in (native, managed):
                    self.assertEqual(struct.unpack_from('<H', bytes.fromhex(result['state']['data']), 0x96)[0], destination)
                    self.assertEqual(result['randomDraws'], [])
                state = native['state']

    def test_rune_expiry_restores_disk_cached_floor_from_native_state(self):
        with gzip.open(ROOT / 'analysis/recovery/episode-1-global-cache-arena-regression.json.gz', 'rt') as stream:
            state = json.load(stream)['state']
        data = bytearray.fromhex(state['data'])
        self.assertEqual(struct.unpack_from('<H', data, 0x96)[0], 16)
        self.assertEqual(struct.unpack_from('<H', data, 0x3d8e + 9 * 36)[0], 0)
        struct.pack_into('<5H', data, 0x4e1e, 1, 127, 0, 0, 0)
        data[0x508] = 1
        struct.pack_into('<H', data, 0x3d8c + 9 * 36, 0)
        struct.pack_into('<H', data, 0x3d8e + 9 * 36, 1)
        caches = dict(state['levelCaches'])
        memory = dict(caches['memory'])
        payload = memory.pop('9')
        caches.update(memory=memory, disk={'1': payload}, nextDiskCacheToken=2)
        state = dict(state, data=data.hex(), levelCaches=caches)
        # 1010:042e touches CRT stream bookkeeping DS:08fe and DS:0a4e-0a4f;
        # DS:4140/4142 are process-local GDI occupancy latches. All gameplay state is compared.
        native, managed = self.compare({'operation': 'player-expiry', 'input': {'elapsed': 10}, 'state': state},
                                       allowed_data_differences=(0x08fe, 0x0a4e, 0x0a4f, 0x4140, 0x4142),
                                       logical_heap_handles=True)
        for result in (native, managed):
            after = bytes.fromhex(result['state']['data'])
            self.assertEqual(struct.unpack_from('<H', after, 0x96)[0], 9)
            self.assertEqual(struct.unpack_from('<H', after, 0x3d8e + 9 * 36)[0], 0)
            self.assertNotIn('1', result['state']['levelCaches']['disk'])

    def test_rune_expiry_constructs_uncached_fixed_floor(self):
        with gzip.open(ROOT / 'analysis/recovery/episode-1-global-cache-arena-regression.json.gz', 'rt') as stream:
            state = json.load(stream)['state']
        data = bytearray.fromhex(state['data'])
        self.assertEqual(struct.unpack_from('<H', data, 0x96)[0], 16)
        self.assertIn('9', state['levelCaches']['memory'])
        struct.pack_into('<2H', data, 0x3d8c + 9 * 36, 0, 0)
        struct.pack_into('<5H', data, 0x4e1e, 1, 127, 0, 0, 0)
        data[0x508] = 1
        caches = dict(state['levelCaches'], memory=dict(state['levelCaches']['memory']))
        del caches['memory']['9']
        state = dict(state, data=data.hex(), levelCaches=caches)
        native, managed = self.compare({'operation': 'player-expiry', 'input': {'elapsed': 10}, 'state': state},
                                       logical_heap_handles=True,
                                       allowed_data_differences=range(0x4140, 0x4144))
        self.assertEqual(len(native['randomDraws']), 10)
        for result in (native, managed):
            self.assertEqual(struct.unpack_from('<H', bytes.fromhex(result['state']['data']), 0x96)[0], 9)

    def test_rune_uncached_fixed_floor_rejects_dangling_cache_marker_atomically(self):
        with gzip.open(ROOT / 'analysis/recovery/episode-1-global-cache-arena-regression.json.gz', 'rt') as stream:
            state = json.load(stream)['state']
        data = bytearray.fromhex(state['data'])
        self.assertNotEqual(struct.unpack_from('<H', data, 0x3d8c + 9 * 36)[0], 0)
        struct.pack_into('<5H', data, 0x4e1e, 1, 127, 0, 0, 0)
        data[0x508] = 1
        caches = dict(state['levelCaches'], memory=dict(state['levelCaches']['memory']))
        del caches['memory']['9']
        state = dict(state, data=data.hex(), levelCaches=caches)
        response = self.managed_step({'operation': 'player-expiry', 'input': {'elapsed': 10}, 'state': state})
        self.assertIn('without a resolved cache payload', response['unsupported'])
        self.assertEqual(response['state'], state)
        self.assertEqual(response['randomDraws'], [])

    def declared_command_paint_host(self,state):
        # Declare process bindings separately, preserving every gameplay byte.
        data=bytearray.fromhex(state['data'])
        for offset,value in ((0x4eae,0x1234),(0x413c,0x7777),(0x413e,0x7778)):
            struct.pack_into('<H',data,offset,value)
        width,height=(struct.unpack_from('<H',data,offset)[0]*32 for offset in (0x495e,0x4d68))
        return dict(state,data=data.hex()),dict(clientRect=[0,0,width,height],dirtyRects=[[0,0,width,height]])

    def test_public_paint_context_scheduler_rest_and_queue_continuity(self):
        traces=json.loads(gzip.decompress((ROOT/'evidence/ghidra/entity-manticore-episode-1.json.gz').read_bytes()))['traces']
        trace=traces[0];state=dict(trace['before'],records=dict(trace['before']['records']))
        state,context=self.declared_command_paint_host(state)
        native,_=self.compare(dict(operation='turn',state=state,paintContext=context,
            input=dict(elapsed=1,stop=False,animationClockCentiseconds=list(range(0,102400,100)))))
        self.assertGreater(len(native['nativePaintEvents']),0)
        self.assertGreater(len(native['randomDraws']),0)
        self.assertTrue(any('tailspikes' in message for message in native['messages']))
        with gzip.open(ROOT/'evidence/ghidra/episode-1-health-rest-oracle.json.gz','rt') as stream:
            rest=json.load(stream)['traces']
        for operation,name in (('health-rest','recover-two-to-three'),('mana-rest','recover-zero-to-three')):
            with self.subTest(operation=operation):
                source=next(item for item in rest if item['name']==name);records=source['recordsBefore']
                state,context=self.declared_command_paint_host(dict(data=source['before'],records=records,nextHandle=max(map(int,records))+2))
                request=dict(operation=operation,state=state,paintContext=context,input={})
                result,_=self.compare(request)
                self.assertIsNotNone(result['paintContract']['afterHost'])
                if operation=='mana-rest':
                    # Actual1038:10ce UpdateWindow(NULL status HWND) cannot
                    # consume the separately declared main window's dirty area.
                    self.assertEqual(struct.unpack_from('<H',bytes.fromhex(state['data']),0x4bea)[0],0)
                    self.assertGreater(result['nativeUpdateWindowCalls'],0)
                    self.assertEqual(result['nativePaintEvents'],[])
                    self.assertEqual(result['paintContract']['afterHost'],context)
        # No-paint insertion retains host geometry, then passes its actual AFTER
        # region into the scheduler instead of resetting dirtiness between calls.
        state,context=self.declared_command_paint_host(dict(data=source['before'],records=records,nextHandle=max(map(int,records))+2))
        inserted,_=self.compare(dict(operation='queue-effect-insert',state=state,paintContext=context,
            input=dict(queue='world',duration=100,type=0,parameter=0,arg0=0,arg1=0)))
        self.assertEqual(inserted['nativePaintEvents'],[])
        self.assertEqual(inserted['paintContract']['afterHost'],context)
        self.compare(dict(operation='turn',state=inserted['state'],paintContext=inserted['paintContract']['afterHost'],input=dict(elapsed=1,stop=False)))

    def test_public_scene_full_invalidates_without_rewriting_before_dirty(self):
        with gzip.open(ROOT/'analysis/recovery/episode-1-global-cache-arena-regression.json.gz','rt') as stream:
            source=json.load(stream)['state']
        state,context=self.declared_command_paint_host(source)
        context['dirtyRects']=[[0,0,32,32]]
        request=dict(operation='scene',state=state,paintContext=context,input={})
        native,_=self.compare(request)
        self.assertEqual(context['dirtyRects'],[[0,0,32,32]])
        self.assertEqual(native['nativePaintEvents'][0]['dirtyRect'],context['clientRect'])
        self.assertFalse(native['paintContract']['wholeNativeCommand'])
        self.assertEqual(native['randomDraws'],[])

    def test_public_paint_context_whole_ordered_item_command(self):
        state,handle=self.inventory_transfer_state(1,2)
        state=step(dict(operation='inventory-transfer',state=state,input=dict(handle=handle,destination='hand')))['state']
        state=dict(state,records=dict(state['records']));raw=bytearray.fromhex(state['records'][str(handle)])[:12]+bytearray(10)
        raw[10]=0x11;struct.pack_into('<5H',raw,12,0x1003,0,1,0x1234,0x5678)
        state['records'][str(handle)]=raw.hex();state,context=self.declared_command_paint_host(state)
        native,_=self.compare(dict(operation='item-use-command',state=state,paintContext=context,input=dict(selectionIndex=7)))
        self.assertTrue(native['oracleContract']['wholeInitialCommand'])
        self.assertNotIn(str(handle),native['state']['records'])

    def test_health_rest_matches_native_from_existing_oracle_state(self):
        with gzip.open(ROOT / 'evidence/ghidra/episode-1-health-rest-oracle.json.gz', 'rt') as stream:
            traces = json.load(stream)['traces']
        trace = next(item for item in traces if item['name'] == 'recover-two-to-three')
        records = trace['recordsBefore']
        state = {'data': trace['before'], 'records': records,
                 'nextHandle': max(map(int, records), default=0x5ffe) + 2}
        native, managed = self.compare({'operation': 'health-rest', 'input': {}, 'state': state})
        data = bytes.fromhex(native['state']['data'])
        self.assertEqual(int.from_bytes(data[0x4cfc:0x4cfe], 'little'), 3)
        self.assertEqual(int.from_bytes(data[0x3cfa:0x3cfe], 'little') -
                         int.from_bytes(bytes.fromhex(trace['before'])[0x3cfa:0x3cfe], 'little'), 600)

    def test_health_rest_interrupt_after_healing_to_full_matches_native(self):
        with gzip.open(ROOT / 'analysis/recovery/episode-1-health-rest-interrupt-after-heal.json.gz', 'rt') as stream:
            case = json.load(stream)
        native, managed = self.compare(case['request'])
        expected = case['expected']
        self.assertEqual(native['messages'], expected['messages'])
        self.assertEqual(native['randomDraws'], expected['randomDraws'])
        for result in (native, managed):
            data = bytes.fromhex(result['state']['data'])
            self.assertEqual(int.from_bytes(data[0x4cfc:0x4cfe], 'little'), expected['health'])
            self.assertEqual(int.from_bytes(data[0x3cfa:0x3cfe], 'little'), expected['clock'])

    def test_mana_rest_matches_native_from_existing_rest_states(self):
        with gzip.open(ROOT / 'evidence/ghidra/episode-1-health-rest-oracle.json.gz', 'rt') as stream:
            traces = json.load(stream)['traces']
        for name in ('recover-zero-to-three', 'already-full', 'visible-near-actor-interrupts'):
            with self.subTest(name=name):
                trace = next(item for item in traces if item['name'] == name)
                records = trace['recordsBefore']
                state = {'data': trace['before'], 'records': records,
                         'nextHandle': max(map(int, records), default=0x5ffe) + 2}
                native, managed = self.compare({'operation': 'mana-rest', 'input': {}, 'state': state})
                self.assertEqual(bytes.fromhex(native['state']['data'])[0x4eb7] & 0x40, 0)
                self.assertEqual(bytes.fromhex(managed['state']['data'])[0x4eb7] & 0x40, 0)

    def test_public_level_six_goblin_death_matches_native(self):
        with gzip.open(ROOT / 'analysis/recovery/episode-1-public-level6-goblin-fighter-lethal-move.json.gz', 'rt') as stream:
            case = json.load(stream)
        native, managed = self.compare({'operation': 'queued-movement', 'input': {'action': case['action']}, 'state': case['state']})
        for result in (native, managed):
            data = bytes.fromhex(result['state']['data'])
            self.assertEqual(int.from_bytes(data[0x4cfc:0x4cfe], 'little', signed=True), case['observed']['health'])
            self.assertEqual(data[0x4eb6], case['observed']['deathFlag'])
            self.assertEqual(len(result['randomDraws']), case['observed']['randomDraws'])
            self.assertEqual(result['messages'], case['observed']['messages'])

    def test_public_stair_entry_advances_destination_scheduler(self):
        case = json.loads((ROOT / 'analysis/recovery/episode-1-public-stair-entry-scheduler.json').read_text())
        native, managed = self.compare(case, logical_heap_handles=True)
        before = bytes.fromhex(case['state']['data'])
        for result in (native, managed):
            data = bytes.fromhex(result['state']['data'])
            self.assertEqual(int.from_bytes(data[0x3cfa:0x3cfe], 'little') -
                             int.from_bytes(before[0x3cfa:0x3cfe], 'little'), 25)
            self.assertEqual(int.from_bytes(data[0x96:0x98], 'little'), 3)

    def test_public_level_six_kobold_death_matches_native(self):
        with gzip.open(ROOT / 'analysis/recovery/episode-1-public-level6-kobold-lethal-move.json.gz', 'rt') as stream:
            case = json.load(stream)
        native, managed = self.compare({'operation': 'queued-movement', 'input': {'action': case['action']}, 'state': case['state']})
        for result in (native, managed):
            data = bytes.fromhex(result['state']['data'])
            self.assertEqual(int.from_bytes(data[0x4cfc:0x4cfe], 'little', signed=True), case['observed']['health'])
            self.assertEqual(data[0x4eb6], case['observed']['deathFlag'])
            self.assertEqual(len(result['randomDraws']), case['observed']['randomDraws'])
            self.assertEqual(result['messages'], case['observed']['messages'])

    def test_public_level_six_giant_rat_poison_death_matches_native(self):
        with gzip.open(ROOT / 'analysis/recovery/episode-1-public-level6-giant-rat-poison-death.json.gz', 'rt') as stream:
            case = json.load(stream)
        native, managed = self.compare({'operation': 'queued-movement',
                                        'input': {'action': case['action']}, 'state': case['state']})
        for result in (native, managed):
            data = bytes.fromhex(result['state']['data'])
            self.assertEqual(int.from_bytes(data[0x4cfc:0x4cfe], 'little', signed=True), case['observed']['health'])
            self.assertEqual(data[0x4eb6], case['observed']['deathFlag'])
            self.assertEqual(len(result['randomDraws']), case['observed']['randomDraws'])
            self.assertEqual(result['messages'], case['observed']['messages'])

    def test_public_search_interrupted_by_lethal_creature_matches_native(self):
        with gzip.open(ROOT / 'analysis/recovery/episode-1-public-search-interrupted-by-creature.json.gz', 'rt') as stream:
            case = json.load(stream)
        native, managed = self.compare({'operation': 'player-search',
                                        'input': {'action': case['action']}, 'state': case['state']})
        for result in (native, managed):
            data = bytes.fromhex(result['state']['data'])
            self.assertEqual(int.from_bytes(data[0x4cfc:0x4cfe], 'little', signed=True), case['observed']['health'])
            self.assertEqual(data[0x4eb6], case['observed']['deathFlag'])
            self.assertEqual(len(result['randomDraws']), case['observed']['randomDraws'])
            self.assertEqual(result['messages'], case['observed']['messages'])

    def test_public_level_six_rat_man_shield_death_matches_native(self):
        with gzip.open(ROOT / 'analysis/recovery/episode-1-public-level6-rat-man-lethal-move.json.gz', 'rt') as stream:
            case = json.load(stream)
        data = bytes.fromhex(case['state']['data'])
        records = {int(handle): bytes.fromhex(record) for handle, record in case['state']['records'].items()}
        x, y = data[0x4d1d], data[0x4d1c]
        cell = 0xce2 + ((y + 1) * 64 + x) * 3
        object_index = data[cell + 2]
        object_handle = struct.unpack_from('<H', data, 0x4960 + object_index * 2)[0]
        actor_handle = struct.unpack_from('<H', records[object_handle])[0]
        self.assertEqual(records[actor_handle][1], case['observed']['actorSpecies'])
        native, managed = self.compare({'operation': 'queued-movement', 'input': {'action': case['action']}, 'state': case['state']})
        for result in (native, managed):
            data = bytes.fromhex(result['state']['data'])
            self.assertEqual(int.from_bytes(data[0x4cfc:0x4cfe], 'little', signed=True), case['observed']['health'])
            self.assertEqual(data[0x4eb6], case['observed']['deathFlag'])
            self.assertEqual(len(result['randomDraws']), case['observed']['randomDraws'])
            self.assertEqual(result['messages'], case['observed']['messages'])

    def test_public_level_sixteen_cave_bear_death_matches_native(self):
        with gzip.open(ROOT / 'analysis/recovery/episode-1-public-level16-cave-bear-lethal-move.json.gz', 'rt') as stream:
            case = json.load(stream)
        state = case['state']; data = bytes.fromhex(state['data'])
        records = {int(handle): bytes.fromhex(record) for handle, record in state['records'].items()}
        player_x, player_y = data[0x4d1d], data[0x4d1c]
        species = set()
        for cell in range(64 * 64):
            object_index = data[0xce2 + cell * 3 + 2]
            object_handle = struct.unpack_from('<H', data, 0x4960 + object_index * 2)[0]
            map_object = records.get(object_handle)
            if map_object is None: continue
            actor_handle = struct.unpack_from('<H', map_object)[0]
            actor = records.get(actor_handle)
            if actor is not None and len(actor) >= 38:
                species.add(actor[1])
                if actor[1] == case['observed']['actorSpecies']:
                    self.assertLessEqual(max(abs(actor[23] - player_x), abs(actor[22] - player_y)), 1)
        self.assertIn(case['observed']['actorSpecies'], species)
        self.assertEqual(struct.unpack_from('<H', data, 0x96)[0], case['observed']['area'])
        native, managed = self.compare({'operation': 'queued-movement',
                                        'input': {'action': case['action']}, 'state': state})
        for result in (native, managed):
            after = bytes.fromhex(result['state']['data'])
            self.assertEqual(int.from_bytes(after[0x4cfc:0x4cfe], 'little', signed=True), case['observed']['health'])
            self.assertEqual(after[0x4eb6], case['observed']['deathFlag'])
            self.assertEqual(len(result['randomDraws']), case['observed']['randomDraws'])
            self.assertEqual(result['messages'], case['observed']['messages'])

    def test_public_heal_animation_due_creature_death_matches_native(self):
        with gzip.open(ROOT / 'analysis/recovery/episode-1-public-heal-animation-huge-ogre-death.json.gz', 'rt') as stream:
            case = json.load(stream)
        before = case['animation']['preFinishState']
        turn_state = case['turn']['state']
        before_data = bytes.fromhex(before['data']); turn_data = bytes.fromhex(turn_state['data'])
        self.assertEqual({index for index, (left, right) in enumerate(zip(before_data, turn_data)) if left != right},
                         {0x4cfc}, 'The final Heal frame should only update the player health before its timed callback.')
        native, managed = self.compare({'operation': 'turn',
                                        'input': {'elapsed': case['turn']['elapsed'], 'stop': False},
                                        'state': turn_state})
        for result in (native, managed):
            actual = result['state']; data = bytes.fromhex(actual['data'])
            expected = case['expected']
            self.assertEqual(data[:0x6000], bytes.fromhex(expected['state']['data'])[:0x6000])
            self.assertEqual(actual['records'], expected['state']['records'])
            self.assertEqual(actual['nextHandle'], expected['state']['nextHandle'])
            self.assertEqual(normalize_level_caches(actual.get('levelCaches')),
                             normalize_level_caches(expected['state'].get('levelCaches')))
            self.assertEqual(result['result'], expected['result'])
            self.assertEqual(result['randomDraws'], expected['randomDraws'])
            self.assertEqual(result['messages'], expected['messages'])
            self.assertEqual(data[0x4eb6], 4)
            self.assertEqual(int.from_bytes(data[0x4cfc:0x4cfe], 'little', signed=True), 0)

    def test_ordinary_movement_commits_gameplay_viewport_before_ranged_ai(self):
        # Existing native odd-descriptor template; vary inputs, never capture a campaign.
        trace=json.loads(gzip.decompress((ROOT/'evidence/ghidra/entity-odd-descriptor-episode-1.json.gz').read_bytes()))['traces'][0]
        for view in ('stale','correct','full','inherited'):
            for option,margin,center,animation in ((0,0,0,0),(1,0,0,1),(1,2,13,0)):
                with self.subTest(view=view,option=option,margin=margin,animation=animation):
                    state=dict(trace['before'],records=dict(trace['before']['records']))
                    data=bytearray.fromhex(state['data']);width=48;height=40;x=40;y=18
                    struct.pack_into('<H',data,0x5ae,0xffff)
                    data[0x4d1c:0x4d20]=bytes((y,x,y,x))
                    now=struct.unpack_from('<I',data,0x3cfa)[0]
                    registry=struct.unpack_from('<H',data,0x4eba)[0]
                    actors=bytes.fromhex(state['records'][str(registry)])
                    for i in range(struct.unpack_from('<H',actors)[0]):
                        handle=struct.unpack_from('<H',actors,4+i*2)[0]
                        actor=bytearray.fromhex(state['records'][str(handle)])
                        struct.pack_into('<I',actor,14,now+10000)
                        if handle==trace['actor']:
                            actor[22]=y+1;actor[23]=x+3;actor[10]=15;actor[11]=0
                            struct.pack_into('<I',actor,14,now-1)
                        state['records'][str(handle)]=actor.hex()
                    actor_index=next(i for i in range(1,256)
                        if (h:=struct.unpack_from('<H',data,0x4960+i*2)[0]) and
                        len(bytes.fromhex(state['records'][str(h)]))==8 and
                        struct.unpack_from('<H',bytes.fromhex(state['records'][str(h)]))[0]==trace['actor'])
                    for yy in range(height):
                        for xx in range(width):
                            off=0xce2+(yy*64+xx)*3;data[off:off+3]=bytes((1,4,0))
                    data[0xce4+((y+1)*64+x+3)*3]=actor_index
                    # Exercise room adjustment as well as margin/edge recentering.
                    if option:
                        for yy in range(y-2,y+3):
                            for xx in range(x-2,width):data[0xce3+(yy*64+xx)*3]|=0x20
                    span=(48,40) if view=='full' else (64,64) if view=='inherited' else (27,28)
                    left,top=(0,0) if view in ('stale','full') else (30,30) if view=='inherited' else (21,12)
                    for off,val in ((0x495e,span[0]),(0x4d68,span[1]),(0x3d84,left),(0x4be8,top),
                            (0x4dde,left+span[0]),(0x3cf6,top+span[1]),(0x336,margin),(0x334,margin),
                            (0x33a,center),(0x338,center),(0xb4,option),(0xb6,animation)):
                        struct.pack_into('<H',data,off,val)
                    data[0x4d1a]=0x81
                    state['data']=data.hex()
                    native,managed=self.compare_movement_with_declared_paint_host(dict(operation='queued-movement',input=dict(action=3,
                        animationClockCentiseconds=list(range(0,102400,100))),state=state),
                        allowed_data_differences={0x4142} if animation else ())
                    if animation:self.assertGreater(native['nativeActorRefreshCalls'],0)
                    nd=bytes.fromhex(native['state']['data']);md=bytes.fromhex(managed['state']['data'])
                    for off in (0x3d84,0x4be8,0x4dde,0x3cf6):self.assertEqual(nd[off:off+2],md[off:off+2])
                    self.assertEqual(nd[0x4d1a],md[0x4d1a]);self.assertEqual(nd[0x4d1a],0x81)
                    self.assertTrue(any(draw['bound']==2 for draw in native['randomDraws']))

    def test_native_queued_movement_dispatch_matches_managed_session(self):
        state = dict(self.traces[0]['before'])
        data = bytearray.fromhex(state['data'])
        # DS:05ae is a process-local merchant-window handle; normalize the closed-window sentinel.
        struct.pack_into('<H', data, 0x5ae, 0xffff)
        state['data'] = data.hex()
        actions = (*range(1, 11), *range(43, 51))
        for action in actions:
            request = dict(operation='queued-movement', input={'action': action}, state=state)
            native, managed = self.compare(request)
            if action in (7, 49):
                self.assertTrue(any('Evil Warrior' in message for message in native['messages']))

    def inventory_transfer_state(self,kind=1,subtype=3,with_belt=False):
        source=self.traces[5]['before']
        state=dict(source,records=dict(source['records']),nextHandle=max(map(int,source['records']))+2)
        data=bytearray.fromhex(state['data']);struct.pack_into('<H',data,0x5ae,65535);data[0x4eb6]=1
        clock=struct.unpack_from('<I',data,0x3cfa)[0]
        registry=bytes.fromhex(state['records'][str(struct.unpack_from('<H',data,0x4eba)[0])])
        for index in range(struct.unpack_from('<H',registry)[0]):
            actor=struct.unpack_from('<H',registry,4+index*2)[0];raw=bytearray.fromhex(state['records'][str(actor)])
            struct.pack_into('<I',raw,14,clock+100000);state['records'][str(actor)]=raw.hex()
        state['data']=data.hex()
        if with_belt:
            made=step(dict(operation='item-factory',state=state,input=dict(kind=15,subtype=3,mode=64,depth=3,attachToBag=True)))
            state=step(dict(operation='equipment-transfer',state=made['state'],input=dict(activate=True,slot=4,handle=made['result'])))['state']
        made=step(dict(operation='item-factory',state=state,input=dict(kind=kind,subtype=subtype,mode=64,depth=3,attachToBag=True)))
        return made['state'],made['result']

    def test_original_ring_boot_whole_equipment_activation_and_removal(self):
        from campaign_route_rules import inventory_transfer_context, inventory_transfer_after_context
        for kind,count,slots in ((13,7,(3,8)),(14,10,(9,))):
            for subtype in range(count):
                for slot in slots:
                    with self.subTest(kind=kind,subtype=subtype,slot=slot):
                        state,handle=self.inventory_transfer_state(kind,subtype)
                        before=bytes.fromhex(state['data']);player=struct.unpack_from('<H',before,0x4dea)[0]
                        raw=bytes.fromhex(state['records'][str(handle)])
                        self.assertEqual(raw[:2],bytes((kind,subtype)))
                        inventory=bytes.fromhex(state['records'][str(player)])
                        self.assertEqual(struct.unpack_from('<H',inventory,43+slot*5)[0],0)
                        request=dict(operation='inventory-transfer',state=state,input=dict(handle=handle,destination='equipment',slot=slot))
                        native,managed=self.compare(request)
                        projection=inventory_transfer_after_context(inventory_transfer_context(state,request['input']),managed['inventoryTransferTail'])
                        native_data=bytes.fromhex(native['state']['data'])
                        for offset,value in projection.items():self.assertEqual(native_data[offset:offset+len(value)],value)
                        equipped=native['state']
                        tail={key[0].lower()+key[1:]:value for key,value in managed['inventoryTransferTail'].items()}
                        self.assertTrue(tail['reachedUiTail'])
                        self.assertFalse(tail['targetIsIcon'])
                        self.assertFalse(tail['fromHand'])
                        inv=bytes.fromhex(equipped['records'][str(player)])
                        self.assertEqual(struct.unpack_from('<H',inv,43+slot*5)[0],handle)
                        self.assertEqual(native['oracleContract'],'whole-native-1020:0ed0')
                        removed,managed_removed=self.compare(dict(operation='inventory-transfer',state=equipped,input=dict(handle=handle,destination='bag')))
                        inv=bytes.fromhex(removed['state']['records'][str(player)])
                        cursed=bytes.fromhex(equipped['records'][str(handle)])[9]&6==4
                        self.assertEqual(struct.unpack_from('<H',inv,43+slot*5)[0],handle if cursed else 0)
                        projection=inventory_transfer_after_context(inventory_transfer_context(equipped,dict(handle=handle,destination='bag')),
                            managed_removed['inventoryTransferTail'])
                        native_data=bytes.fromhex(removed['state']['data'])
                        for offset,value in projection.items():self.assertEqual(native_data[offset:offset+len(value)],value)
                        removed_tail={key[0].lower()+key[1:]:value for key,value in managed_removed['inventoryTransferTail'].items()}
                        self.assertEqual(removed_tail['reachedUiTail'],not cursed)
                        if not cursed:
                            self.assertTrue(removed_tail['fromHand'])  # Original fixed inventory source, not only free hand7.
                            self.assertTrue(removed_tail['targetIsIcon'])
                        if cursed:self.assertTrue(removed['messages'])

    def test_fixed_equipment_nonbag_transfer_refuses_before_mutation(self):
        state,handle=self.inventory_transfer_state(14,1)
        state=step(dict(operation='inventory-transfer',state=state,input=dict(handle=handle,destination='equipment',slot=9)))['state']
        request=dict(operation='inventory-transfer',state=state,input=dict(handle=handle,destination='hand'))
        before=json.dumps(state,sort_keys=True)
        with self.assertRaisesRegex(NotImplementedError,'Original1020:0ed0 fixed-equipment source'):
            step(request)
        self.assertEqual(json.dumps(state,sort_keys=True),before)
        # This operation envelope refuses before constructing a managed session,
        # so its protocol is a named input error, not a simulated gameplay result.
        self.managed.stdin.write(json.dumps(request,separators=(',',':'))+'\n')
        self.managed.stdin.flush()
        managed=json.loads(self.managed.stdout.readline())
        self.assertEqual(managed['errorType'],'NotSupportedException')
        self.assertIn('Original1020:0ed0 fixed-equipment source',managed['error'])
        self.assertEqual(json.dumps(state,sort_keys=True),before)

    def test_inventory_transfer_whole_native_hand_and_actual_belt_roundtrip_costs(self):
        for destination in ('hand','belt'):
            for kind,subtype in ((1,3),(2,2),(3,2)):
                with self.subTest(destination=destination,kind=kind):
                    state,handle=self.inventory_transfer_state(kind,subtype,with_belt=destination=='belt')
                    before=bytes.fromhex(state['data']);start=struct.unpack_from('<I',before,0x3cfa)[0]
                    inp=dict(handle=handle,destination=destination)
                    if destination=='belt':inp['slot']=1
                    native,_=self.compare(dict(operation='inventory-transfer',state=state,input=inp),
                        split_multiline_messages=True)
                    middle=bytes.fromhex(native['state']['data'])
                    factor,divisor=struct.unpack_from('<H',before,0x4d16)[0],struct.unpack_from('<H',before,0x4d14)[0]
                    self.assertEqual(struct.unpack_from('<I',middle,0x3cfa)[0]-start,max(1,100*factor//divisor)&65535)
                    reverse,_=self.compare(dict(operation='inventory-transfer',state=native['state'],input=dict(handle=handle,destination='bag')),
                        split_multiline_messages=True)
                    end=bytes.fromhex(reverse['state']['data'])
                    self.assertEqual(struct.unpack_from('<I',end,0x3cfa)[0]-struct.unpack_from('<I',middle,0x3cfa)[0],max(1,(50 if destination=='hand' else 100)*factor//divisor)&65535)

    def test_inventory_transfer_same_hand_early_and_same_belt_empty_slot_selection(self):
        state,handle=self.inventory_transfer_state(with_belt=True)
        first,_=self.compare(dict(operation='inventory-transfer',state=state,input=dict(handle=handle,destination='hand')),split_multiline_messages=True)
        same,_=self.compare(dict(operation='inventory-transfer',state=first['state'],input=dict(handle=handle,destination='hand')),split_multiline_messages=True)
        self.assertEqual(struct.unpack_from('<H',bytes.fromhex(same['state']['data']),0x1c8)[0],65535)
        self.assertEqual(same['state']['records'],first['state']['records'])
        belt,_=self.compare(dict(operation='inventory-transfer',state=same['state'],input=dict(handle=handle,destination='belt',slot=0)),split_multiline_messages=True)
        shifted,_=self.compare(dict(operation='inventory-transfer',state=belt['state'],input=dict(handle=handle,destination='belt',slot=1)),split_multiline_messages=True)
        data=bytes.fromhex(shifted['state']['data'])
        self.assertEqual(struct.unpack_from('<H',data,0x4b7e)[0],0) # valid now-empty slot, not nonempty-item count
        self.assertEqual(struct.unpack_from('<H',data,0x4914)[0],1)

    def test_inventory_transfer_native_occupied_and_capacity_failure_restore_order(self):
        for branch in ('occupied-hand','occupied-belt','full-belt','cursed-hand'):
            with self.subTest(branch=branch):
                state,first=self.inventory_transfer_state(with_belt='belt' in branch)
                if branch!='full-belt':
                    dest='belt' if branch=='occupied-belt' else 'hand'
                    state=step(dict(operation='inventory-transfer',state=state,input=dict(handle=first,destination=dest,**({'slot':0} if dest=='belt' else {}))))['state']
                if branch=='cursed-hand':
                    raw=bytearray.fromhex(state['records'][str(first)]);raw[9]=(raw[9]&~6)|4;state['records'][str(first)]=raw.hex()
                    handle=first;inp=dict(handle=handle,destination='bag')
                else:
                    made=step(dict(operation='item-factory',state=state,input=dict(kind=2,subtype=3,mode=64,depth=3,attachToBag=True)))
                    state=made['state'];handle=made['result']
                    # Leave the attempted item in the middle: failed variable-bag
                    # restoration is native append-at-END, not original-index repair.
                    extra=step(dict(operation='item-factory',state=state,input=dict(kind=1,subtype=4,mode=64,depth=3,attachToBag=True)))
                    state=extra['state'];inp=dict(handle=handle,destination='hand' if branch=='occupied-hand' else 'belt')
                    if inp['destination']=='belt':inp['slot']=0
                before=bytes.fromhex(state['data']);player=struct.unpack_from('<H',before,0x4dea)[0]
                inventory=bytes.fromhex(state['records'][str(player)]);bag=struct.unpack_from('<H',inventory,108)[0]
                if branch=='full-belt':
                    belt=struct.unpack_from('<H',inventory,63)[0];raw=bytearray.fromhex(state['records'][str(belt)])
                    raw[20:28]=raw[12:20];state['records'][str(belt)]=raw.hex()
                native,_=self.compare(dict(operation='inventory-transfer',state=state,input=inp),
                    split_multiline_messages=True)
                after=bytes.fromhex(native['state']['data']);elapsed=struct.unpack_from('<I',after,0x3cfa)[0]-struct.unpack_from('<I',before,0x3cfa)[0]
                self.assertEqual(elapsed,0 if branch=='occupied-hand' else 50 if branch=='cursed-hand' else 100)
                if branch in ('occupied-belt','full-belt'):
                    raw=bytes.fromhex(native['state']['records'][str(bag)]);count=struct.unpack_from('<H',raw,36)[0]
                    self.assertEqual(struct.unpack_from('<H',raw,43+(count-1)*5)[0],handle)
                elif branch=='occupied-hand':self.assertEqual(native['state']['records'][str(bag)],state['records'][str(bag)])

    def test_inventory_transfer_native_container_parent_changes_without_passive_effects(self):
        for destination in ('hand','belt'):
            with self.subTest(destination=destination):
                state,handle=self.inventory_transfer_state(16,1,with_belt=destination=='belt')
                data=bytes.fromhex(state['data']);player=struct.unpack_from('<H',data,0x4dea)[0]
                root=bytes.fromhex(state['records'][str(player)]);target=player if destination=='hand' else struct.unpack_from('<H',root,63)[0]
                native,_=self.compare(dict(operation='inventory-transfer',state=state,input=dict(handle=handle,destination=destination,**({'slot':2} if destination=='belt' else {}))),
                    split_multiline_messages=True)
                self.assertEqual(struct.unpack_from('<H',bytes.fromhex(native['state']['records'][str(handle)]),10)[0],target)

    def test_inventory_transfer_native_equipment_conflict_preflight_preserves_bag_order_time(self):
        for target in (2,5):
            with self.subTest(target=target):
                state,_=self.inventory_transfer_state()
                data=bytes.fromhex(state['data']);player=struct.unpack_from('<H',data,0x4dea)[0]
                root=bytes.fromhex(state['records'][str(player)]);bag=struct.unpack_from('<H',root,108)[0]
                contents=bytes.fromhex(state['records'][str(bag)]);armor=struct.unpack_from('<H',contents,43)[0]
                state=step(dict(operation='item-drop',state=state,input=dict(handle=armor)))['state']
                state=step(dict(operation='equipment-transfer',state=state,input=dict(activate=False,slot=2)))['state']
                first_kind,first_subtype,first_slot=(8,1,5) if target==2 else (6,17,2)
                made=step(dict(operation='item-factory',state=state,input=dict(kind=first_kind,subtype=first_subtype,mode=64,depth=3,attachToBag=True)))
                state=step(dict(operation='equipment-transfer',state=made['state'],input=dict(activate=True,slot=first_slot,handle=made['result'])))['state']
                made=step(dict(operation='item-factory',state=state,input=dict(kind=6 if target==2 else 8,subtype=17 if target==2 else 1,mode=64,depth=3,attachToBag=True)))
                state=made['state'];handle=made['result'];before=bytes.fromhex(state['data'])
                native,_=self.compare(dict(operation='inventory-transfer',state=state,input=dict(handle=handle,destination='equipment',slot=target)),
                    split_multiline_messages=True)
                self.assertEqual(native['state']['records'][str(bag)],state['records'][str(bag)])
                self.assertEqual(bytes.fromhex(native['state']['data'])[0x3cfa:0x3cfe],before[0x3cfa:0x3cfe])
                self.assertEqual(native['randomDraws'],[])

    def test_original_water_selection_accepts_save_compacted_and_unused_capacity(self):
        for capacity in (0,2):
            with self.subTest(capacity=capacity):
                state,handle=self.inventory_transfer_state(1,0)
                raw=bytearray.fromhex(state['records'][str(handle)])
                self.assertEqual(raw[10]&15,0)
                # Original22e6 writes capacity=count and a minimum22-byte record.
                # The actual failed saved Water record was separately replayed
                # from its unchanged save; CI needs no runtime-save artifact.
                raw=raw[:22]+bytearray(max(0,12+capacity*10-22));raw[10]=capacity<<4
                if capacity:raw[12:]=bytes((0xa7,))*(len(raw)-12)
                state['records'][str(handle)]=raw.hex()
                held,_=self.compare(dict(operation='inventory-transfer',state=state,input=dict(handle=handle,destination='hand')),
                    split_multiline_messages=True)
                before=bytes.fromhex(held['state']['data'])
                native,_=self.compare(dict(operation='item-use-selection',state=held['state'],input=dict(selectionIndex=7)),split_multiline_messages=True)
                after=bytes.fromhex(native['state']['data'])
                self.assertTrue(native['oracleContract']['originalSelectionPreserved'])
                self.assertNotIn(str(handle),native['state']['records'])
                self.assertEqual(after[0x3d6c]&1,1)
                self.assertGreater(struct.unpack_from('<I',after,0x3cfa)[0],struct.unpack_from('<I',before,0x3cfa)[0])
                self.assertIn('Nothing happens...',native['messages'])

    def junk_sale_state(self,kind=6,subtype=1,known=False,shop=3):
        source=self.traces[1 if shop==3 else 3]['before']
        state=dict(source,records=dict(source['records']),nextHandle=max(map(int,source['records']))+2)
        data=bytearray.fromhex(state['data']);x,y=data[0x4d1d],data[0x4d1c]
        registry=bytes.fromhex(state['records'][str(struct.unpack_from('<H',data,0x4eba)[0])])
        clock=struct.unpack_from('<I',data,0x3cfa)[0]
        for index in range(struct.unpack_from('<H',registry)[0]):
            actor=struct.unpack_from('<H',registry,4+index*2)[0];raw=bytearray.fromhex(state['records'][str(actor)])
            struct.pack_into('<I',raw,14,clock+10000);state['records'][str(actor)]=raw.hex()
        index=next(i for i in range(1,256) if struct.unpack_from('<H',data,0x4960+i*2)[0]==0)
        event={0:3,1:4,3:6,4:15,5:16,6:17,7:18}[shop]
        handle=state['nextHandle'];state['nextHandle']+=2;obj=bytearray(8);obj[5]=event<<2;obj[6:8]=bytes((y,x+1))
        state['records'][str(handle)]=obj.hex();struct.pack_into('<H',data,0x4960+index*2,handle)
        offset=0xce2+(y*64+x)*3;data[offset:offset+3]=bytes((1,0,0));data[offset+3:offset+6]=bytes((1,1,index))
        data[0x4d1e:0x4d20]=bytes((y,x));struct.pack_into('<H',data,0x5ae,65535)
        struct.pack_into('<H',data,0x4d88,1);struct.pack_into('<H',data,0x4cbc,0);data[0x4eb6]=1;state['data']=data.hex()
        entered=step(dict(operation='queued-movement',state=state,input=dict(action=3)))['state']
        made=step(dict(operation='item-factory',state=entered,input=dict(kind=kind,subtype=subtype,mode=64,depth=4,attachToBag=True)))
        handle=made['result'];state=made['state'];raw=bytearray.fromhex(state['records'][str(handle)])
        if (kind,subtype)==(16,13):
            # The factory returns an intermediate purse with four null slots.
            # Complete its native denomination records before treating it as a
            # usable empty purse:1058:1700 dereferences all four slot handles.
            original_data=bytes.fromhex(source['data']);player=struct.unpack_from('<H',original_data,0x4dea)[0]
            inventory=bytes.fromhex(source['records'][str(player)])
            purse=bytes.fromhex(source['records'][str(struct.unpack_from('<H',inventory,113)[0])])
            for index in range(4):
                template=bytes.fromhex(source['records'][str(struct.unpack_from('<H',purse,43+index*5)[0])])
                coin=bytearray(template);struct.pack_into('<I',coin,18,0)
                child=state['nextHandle'];state['nextHandle']+=2;state['records'][str(child)]=coin.hex()
                struct.pack_into('<H',raw,43+index*5,child)
        raw[9]=(raw[9]|1) if known else (raw[9]&254);state['records'][str(handle)]=raw.hex()
        return state,handle

    def retail_buy_state(self,shop):
        state,_=self.junk_sale_state(6,1,True,shop=shop)
        data=bytes.fromhex(state['data']);stock=struct.unpack_from('<H',data,0x52e+shop*14)[0]
        raw=bytes.fromhex(state['records'][str(stock)])
        offered=[struct.unpack_from('<H',raw,43+i*5)[0] for i in range(struct.unpack_from('<H',raw,36)[0])]
        handle=next(h for h in offered if not bytes.fromhex(state['records'][str(h)])[9]&8)
        return state,handle,stock

    def test_retail_buy_whole_native_question_yes_no_pending_six_merchants(self):
        for shop in (0,1,4,5,6,7):
            state,handle,stock=self.retail_buy_state(shop)
            data=bytearray.fromhex(state['data']);struct.pack_into('<I',data,0x4c62,100000)
            state=dict(state,data=data.hex())
            for proceed in (None,False,True):
                with self.subTest(shop=shop,proceed=proceed):
                    inputs=dict(handle=handle)
                    if proceed is not None:inputs['proceed']=proceed
                    request=dict(operation='merchant-buy',state=state,input=inputs)
                    native,managed=self.compare(request,split_multiline_messages=True)
                    self.assertEqual(managed['purchaseDialog'],native['purchaseDialog'])
                    after=bytes.fromhex(native['state']['data'])
                    dialog=native['purchaseDialog']
                    self.assertEqual(dialog['pending'],proceed is None)
                    self.assertEqual(dialog['answered'],proceed is not None)
                    self.assertEqual(dialog['wholeCallerCompleted'],proceed is not None)
                    self.assertTrue(dialog['text'])
                    self.assertGreater(dialog['price'],0)
                    self.assertEqual(dialog['reachedUiTail'],proceed is True)
                    self.assertEqual(native['oracleContract'],'whole-native-1020:0ed0')
                    if proceed is not True:
                        self.assertEqual(after[0x3cfa:0x3cfe],data[0x3cfa:0x3cfe])
                        self.assertEqual(native['randomDraws'],[])
                        self.assertEqual(native['state']['records'],state['records'])
                    else:
                        self.assertGreater(struct.unpack_from('<I',after,0x3cfa)[0],struct.unpack_from('<I',data,0x3cfa)[0])
                        finalstock=bytes.fromhex(native['state']['records'][str(stock)])
                        remaining=[struct.unpack_from('<H',finalstock,43+i*5)[0]
                            for i in range(struct.unpack_from('<H',finalstock,36)[0])]
                        if handle in remaining:
                            self.assertTrue(any('too heavy' in line.lower() for line in native['messages']))
                        else:
                            self.assertLess(struct.unpack_from('<I',after,0x4c62)[0],100000)

    def test_retail_buy_last_stock_row_uses_native_signed_selection_clamp(self):
        for shop in (0,1,4,5,6,7):
            with self.subTest(shop=shop):
                state,_,stock=self.retail_buy_state(shop)
                data=bytearray.fromhex(state['data']);struct.pack_into('<I',data,0x4c62,100000)
                state=dict(state,data=data.hex())
                raw=bytes.fromhex(state['records'][str(stock)])
                count=struct.unpack_from('<H',raw,36)[0]
                quantity_rows=[i for i in range(count) if bytes.fromhex(state['records'][str(
                    struct.unpack_from('<H',raw,43+i*5)[0])])[9]&8]
                self.assertEqual(quantity_rows,[], 'Original generated stock unexpectedly requires a quantity decision')
                handle=struct.unpack_from('<H',raw,43+(count-1)*5)[0]
                # All generated stock rows in this bounded matrix are ordinary,
                # so no unproven quantity-dialog decision is supplied.
                self.assertFalse(bytes.fromhex(state['records'][str(handle)])[9]&8)
                native,managed=self.compare(dict(operation='merchant-buy',state=state,input=dict(handle=handle,proceed=True)),
                    split_multiline_messages=True)
                self.assertEqual(managed['purchaseDialog'],native['purchaseDialog'])
                self.assertTrue(native['purchaseDialog']['reachedUiTail'])
                after=bytes.fromhex(native['state']['data'])
                aftercount=native['purchaseDialog']['sourceCount']
                expected=65535 if aftercount==0 else count-2 if count-1>=aftercount else count-1
                self.assertEqual(struct.unpack_from('<H',after,0x4b6d)[0],expected)

    def test_retail_buy_native_wallet_bank_insufficient_and_failed_capacity(self):
        for mode in ('wallet','bank','insufficient','full-bag'):
            with self.subTest(mode=mode):
                state,handle,stock=self.retail_buy_state(1)
                data=bytearray.fromhex(state['data']);struct.pack_into('<I',data,0x4c62,0)
                state=dict(state,data=data.hex())
                if mode=='wallet':
                    state=step(dict(operation='currency-change',state=state,input=dict(mode='credit',index=3,amount=100)))['state']
                elif mode in ('bank','full-bag'):
                    struct.pack_into('<I',data,0x4c62,100000);state=dict(state,data=data.hex())
                else:
                    player=struct.unpack_from('<H',data,0x4dea)[0]
                    inv=bytes.fromhex(state['records'][str(player)]);purse=struct.unpack_from('<H',inv,113)[0]
                    raw=bytes.fromhex(state['records'][str(purse)])
                    wallet=sum(struct.unpack_from('<I',bytes.fromhex(state['records'][str(struct.unpack_from('<H',raw,43+i*5)[0])]),18)[0]*10**i for i in range(4))
                    state=step(dict(operation='currency-change',state=state,input=dict(mode='pay',amount=wallet)))['state']
                before=bytes.fromhex(state['data'])
                if mode=='full-bag':
                    player=struct.unpack_from('<H',before,0x4dea)[0]
                    inv=bytes.fromhex(state['records'][str(player)]);bag=struct.unpack_from('<H',inv,108)[0]
                    raw=bytearray.fromhex(state['records'][str(bag)]);raw[20:28]=raw[12:20]
                    state=dict(state,records=dict(state['records'],**{str(bag):raw.hex()}))
                native,managed=self.compare(dict(operation='merchant-buy',state=state,input=dict(handle=handle,proceed=True)),
                    split_multiline_messages=True)
                self.assertEqual(managed['purchaseDialog'],native['purchaseDialog'])
                after=bytes.fromhex(native['state']['data']);tail=mode!='insufficient'
                self.assertEqual(native['purchaseDialog']['reachedUiTail'],tail)
                self.assertEqual(struct.unpack_from('<I',after,0x3cfa)[0]>struct.unpack_from('<I',before,0x3cfa)[0],tail)
                finalstock=bytes.fromhex(native['state']['records'][str(stock)])
                remaining=[struct.unpack_from('<H',finalstock,43+i*5)[0] for i in range(struct.unpack_from('<H',finalstock,36)[0])]
                self.assertEqual(handle in remaining,mode in ('insufficient','full-bag'))
                if mode=='full-bag':self.assertTrue(any('too heavy' in text.lower() for text in native['messages']))
                self.assertEqual(native['randomDraws'],[])

    def test_retail_buy_runs_due_healing_after_pre_time_selection_tail(self):
        for due in (False,True):
            with self.subTest(due=due):
                state,handle,stock=self.retail_buy_state(1)
                data=bytearray.fromhex(state['data'])
                struct.pack_into('<I',data,0x4c62,100000)
                struct.pack_into('<H',data,0xb6,0)  # Original animation option OFF.
                maximum=struct.unpack_from('<H',data,0x4cfe)[0]
                struct.pack_into('<H',data,0x4cfc,max(1,maximum//2))
                self.assertEqual(struct.unpack_from('<H',data,0x4154)[0],0)
                # 02e4 consumes minute ticks, not centiseconds. Preserve the
                # original non-due50-minute input, then cross a real minute.
                struct.pack_into('<5H',data,0x4de0,1 if due else 50,100,20,8,0)
                if due:data[0x4c56:0x4c59]=bytes((11,4,9))
                state=dict(state,data=data.hex())
                native,managed=self.compare(dict(operation='merchant-buy',state=state,input=dict(handle=handle,proceed=True)),
                    split_multiline_messages=True)
                self.assertEqual(managed['purchaseDialog'],native['purchaseDialog'])
                after=bytes.fromhex(native['state']['data'])
                if due:
                    self.assertGreater(struct.unpack_from('<H',after,0x4cfc)[0],struct.unpack_from('<H',data,0x4cfc)[0])
                    self.assertEqual(struct.unpack_from('<H',after,0x4de0)[0],0)
                    self.assertTrue(any('feel' in line.lower() for line in native['messages'][1:]))
                else:
                    self.assertEqual(after[0x4de0:0x4dea],data[0x4de0:0x4dea])
                    self.assertEqual(after[0x4cfc:0x4cfe],data[0x4cfc:0x4cfe])
                self.assertEqual(struct.unpack_from('<I',after,0x3cfa)[0],struct.unpack_from('<I',data,0x3cfa)[0]+100)
                count=struct.unpack_from('<H',bytes.fromhex(native['state']['records'][str(stock)]),36)[0]
                self.assertEqual(native['purchaseDialog']['sourceCount'],count)
                self.assertTrue(native['purchaseDialog']['reachedUiTail'])
                self.assertEqual(native['randomDraws'],[])

    def test_retail_sale_whole_native_confirmation_yes_no_six_merchants(self):
        for shop,kind,subtype in ((0,6,1),(1,2,1),(4,10,1),(5,6,1),(6,3,1),(7,12,1)):
            for proceed in (False,True):
                with self.subTest(shop=shop,proceed=proceed):
                    state,handle=self.junk_sale_state(kind,subtype,True,shop=shop)
                    before=bytes.fromhex(state['data']);clock=struct.unpack_from('<I',before,0x3cfa)[0]
                    native,_=self.compare(dict(operation='merchant-sale',state=state,input=dict(handle=handle,proceed=proceed)),
                        split_multiline_messages=True)
                    self.assertEqual(native['oracleContract'],'whole-native-1020:0ed0')
                    self.assertTrue(any('Take it?' in message for message in native['messages']))
                    self.assertEqual(struct.unpack_from('<I',bytes.fromhex(native['state']['data']),0x3cfa)[0]>clock,proceed)
                    inventory=bytes.fromhex(state['records'][str(struct.unpack_from('<H',before,0x4dea)[0])])
                    bag=struct.unpack_from('<H',inventory,108)[0]
                    after_bag=bytes.fromhex(native['state']['records'][str(bag)])
                    self.assertEqual(handle not in [struct.unpack_from('<H',after_bag,43+i*5)[0] for i in range(struct.unpack_from('<H',after_bag,36)[0])],proceed)

    def test_retail_sale_native_unknown_counter_gate_and_actual_curse(self):
        for branch in ('unknown-accepted','counter-four-refusal','unknown-cursed-discard','known-cursed-refusal','known-zero-refusal'):
            with self.subTest(branch=branch):
                known=branch.startswith('known')
                state,handle=self.junk_sale_state(6,1,known,shop=5)
                data=bytearray.fromhex(state['data']);raw=bytearray.fromhex(state['records'][str(handle)])
                before_clock=struct.unpack_from('<I',data,0x3cfa)[0]
                counter=4 if branch=='counter-four-refusal' else 3 if branch=='unknown-cursed-discard' else 0
                data[0x52a+5*14]=(data[0x52a+5*14]&~7)|counter
                if 'cursed' in branch:raw[9]=(raw[9]&~6)|4
                if branch=='known-zero-refusal':struct.pack_into('<I',raw,2,0)
                state['data']=data.hex();state['records'][str(handle)]=raw.hex()
                native,_=self.compare(dict(operation='merchant-sale',state=state,input=dict(handle=handle,proceed=True)),
                    split_multiline_messages=True)
                after=bytes.fromhex(native['state']['data'])
                refused=branch.endswith('refusal')
                self.assertEqual(any('Take it?' in text for text in native['messages']),not refused)
                self.assertEqual(struct.unpack_from('<I',after,0x3cfa)[0]>before_clock,not refused)
                if branch=='unknown-cursed-discard':
                    self.assertNotIn(str(handle),native['state']['records'])
                    self.assertEqual(after[0x52a+5*14]&7,4)
                elif refused:self.assertEqual(native['state']['records'][str(handle)],raw.hex())

    def test_retail_sale_native_charged_reconditioning_threshold_and_order(self):
        for kind,subtype in ((3,2),(4,1)):
            for charges in (0,4,5):
                with self.subTest(kind=kind,charges=charges):
                    state,handle=self.junk_sale_state(kind,subtype,True,shop=6)
                    raw=bytearray.fromhex(state['records'][str(handle)])
                    raw[8]|=0x20;packed=struct.unpack_from('<H',raw,14)[0]
                    struct.pack_into('<H',raw,14,(packed&3)|(charges<<2))
                    state['records'][str(handle)]=raw.hex()
                    native,_=self.compare(dict(operation='merchant-sale',state=state,input=dict(handle=handle,proceed=True)),
                        split_multiline_messages=True)
                    bounds=[draw['bound'] for draw in native['randomDraws']]
                    if charges<5:self.assertEqual(bounds[:2],[8 if kind==3 else 3,100])
                    else:self.assertEqual(bounds,[])

    def test_retail_sale_native_full_stock_restores_source_without_credit(self):
        state,handle=self.junk_sale_state(6,1,True,shop=5)
        before=bytes.fromhex(state['data']);stock=struct.unpack_from('<H',before,0x52e+5*14)[0]
        raw=bytearray.fromhex(state['records'][str(stock)]);raw[20:28]=raw[12:20]
        state['records'][str(stock)]=raw.hex()
        native,_=self.compare(dict(operation='merchant-sale',state=state,input=dict(handle=handle,proceed=True)),
            split_multiline_messages=True)
        after=bytes.fromhex(native['state']['data'])
        self.assertIn(str(handle),native['state']['records'])
        inventory=bytes.fromhex(state['records'][str(struct.unpack_from('<H',before,0x4dea)[0])])
        bag,purse=struct.unpack_from('<H',inventory,108)[0],struct.unpack_from('<H',inventory,113)[0]
        bag_record=bytes.fromhex(native['state']['records'][str(bag)])
        self.assertIn(handle,[struct.unpack_from('<H',bag_record,43+i*5)[0] for i in range(struct.unpack_from('<H',bag_record,36)[0])])
        self.assertEqual(native['state']['records'][str(stock)],raw.hex())
        wallet=bytes.fromhex(state['records'][str(purse)])
        for index in range(4):
            coin=struct.unpack_from('<H',wallet,43+index*5)[0]
            self.assertEqual(native['state']['records'][str(coin)],state['records'][str(coin)])
        self.assertEqual(after[0x4c62:0x4c66],before[0x4c62:0x4c66])
        self.assertTrue(any('too heavy' in text.lower() for text in native['messages']))
        self.assertGreater(struct.unpack_from('<I',after,0x3cfa)[0],struct.unpack_from('<I',before,0x3cfa)[0])

    def test_junk_sale_whole_native_modal_identification_credit_free_and_time(self):
        for kind,subtype,known in ((6,1,False),(1,1,False),(3,2,False),(16,0,True),(16,13,True)):
            for proceed in (False,True):
                with self.subTest(kind=kind,subtype=subtype,known=known,proceed=proceed):
                    state,handle=self.junk_sale_state(kind,subtype,known)
                    before=bytes.fromhex(state['data']);clock=struct.unpack_from('<I',before,0x3cfa)[0]
                    native,_=self.compare(dict(operation='merchant-sale',state=state,input=dict(handle=handle,proceed=proceed)),
                        split_multiline_messages=True)
                    after=bytes.fromhex(native['state']['data'])
                    self.assertEqual(handle not in map(int,native['state']['records']),proceed)
                    self.assertEqual(struct.unpack_from('<I',after,0x3cfa)[0]>clock,proceed)
                    self.assertEqual(native['randomDraws'],[])
                    self.assertEqual(after[0x5ae:0x5b0],b'\x03\0')

    def test_junk_sale_null_denomination_purse_uses_native_value(self):
        for alias in (0,1):
            for proceed in (False,True):
                with self.subTest(alias=alias,proceed=proceed):
                    state,handle=self.junk_sale_state(16,13,True)
                    raw=bytearray.fromhex(state['records'][str(handle)])
                    for slot in range(4):struct.pack_into('<H',raw,43+slot*5,0)
                    state['records'][str(handle)]=raw.hex()
                    data=bytearray.fromhex(state['data'])
                    struct.pack_into('<H',data,0,0);struct.pack_into('<I',data,18,alias)
                    state['data']=data.hex()
                    native,_=self.compare(dict(operation='merchant-sale',state=state,input=dict(handle=handle,proceed=proceed)),
                        split_multiline_messages=True)
                    self.assertEqual(str(handle) not in native['state']['records'],proceed and alias==0)

    def test_junk_sale_native_zero_value_and_charged_flag_items(self):
        for property in ('zero-value','charged-flag'):
            with self.subTest(property=property):
                state,handle=self.junk_sale_state(6,1,True)
                raw=bytearray.fromhex(state['records'][str(handle)])
                if property=='zero-value':struct.pack_into('<I',raw,2,0)
                else:raw[8]|=0x20
                state['records'][str(handle)]=raw.hex()
                native,_=self.compare(dict(operation='merchant-sale',state=state,input=dict(handle=handle,proceed=True)),
                    split_multiline_messages=True)
                self.assertIn('25 C.P.',native['messages'][0]);self.assertNotIn(str(handle),native['state']['records'])
                self.assertEqual(native['randomDraws'],[])

    def test_junk_sale_native_post_action_monster_warning_complete_predicate(self):
        for branch in ('none','lit-inactive','lit-active','hidden','unlit-far','unlit-boundary'):
            with self.subTest(branch=branch):
                state,handle=self.junk_sale_state(6,1,True)
                data=bytearray.fromhex(state['data']);x,y=data[0x4d1d],data[0x4d1c]
                registry=struct.unpack_from('<H',data,0x4eba)[0]
                entries=bytearray.fromhex(state['records'][str(registry)])
                actor=struct.unpack_from('<H',entries,4)[0]
                # Keep a valid single mapped actor and retain unused allocated
                # actor records as opaque heap records, rather than invent species.
                actor_index=None
                for index in range(1,256):
                    object_handle=struct.unpack_from('<H',data,0x4960+index*2)[0]
                    if not object_handle:continue
                    obj=bytearray.fromhex(state['records'][str(object_handle)])
                    if not struct.unpack_from('<H',obj)[0]:continue
                    if struct.unpack_from('<H',obj)[0]==actor:actor_index=index
                    else:obj[:2]=bytes(2);state['records'][str(object_handle)]=obj.hex()
                self.assertIsNotNone(actor_index)
                for cell in range(64*64):
                    if data[0xce4+cell*3]==actor_index:data[0xce4+cell*3]=0
                distance=2 if branch=='unlit-boundary' else 3
                ax=x-distance
                for xx in range(ax,x):
                    offset=0xce2+(y*64+xx)*3;data[offset:offset+3]=bytes((1,0,0))
                object_handle=struct.unpack_from('<H',data,0x4960+actor_index*2)[0]
                obj=bytearray.fromhex(state['records'][str(object_handle)]);obj[6:8]=bytes((y,ax))
                if branch=='none':obj[:2]=bytes(2)
                state['records'][str(object_handle)]=obj.hex()
                raw=bytearray.fromhex(state['records'][str(actor)]);raw[22:24]=bytes((y,ax))
                raw[10]=1 if branch=='lit-active' else 0;state['records'][str(actor)]=raw.hex()
                offset=0xce2+(y*64+ax)*3;data[offset+2]=actor_index
                if branch.startswith('lit') or branch=='hidden':data[offset+1]|=4
                if branch=='hidden':data[0xce2+(y*64+x-1)*3]=39
                struct.pack_into('<H',entries,0,0 if branch=='none' else 1)
                state['records'][str(registry)]=entries.hex();state['data']=data.hex()
                native,_=self.compare(dict(operation='merchant-sale',state=state,input=dict(handle=handle,proceed=True)),
                    split_multiline_messages=True)
                expected=branch in ('lit-inactive','lit-active','unlit-boundary')
                self.assertEqual('You see a monster!' in native['messages'],expected)

    def test_junk_sale_native_currency_fallback_and_free_order(self):
        for fallback in ('no-purse','full-purse','full-purse-and-bag'):
            with self.subTest(fallback=fallback):
                state,handle=self.junk_sale_state(6,1,True)
                data=bytearray.fromhex(state['data']);player=struct.unpack_from('<H',data,0x4dea)[0]
                inventory=bytearray.fromhex(state['records'][str(player)])
                purse=struct.unpack_from('<H',inventory,113)[0]
                if fallback=='no-purse':
                    wallet=bytes.fromhex(state['records'][str(purse)])
                    struct.pack_into('<H',inventory,113,0)
                    for offset in (12,16):struct.pack_into('<I',inventory,offset,struct.unpack_from('<I',inventory,offset)[0]-struct.unpack_from('<I',wallet,offset)[0])
                    state['records'][str(player)]=inventory.hex()
                else:
                    wallet=bytearray.fromhex(state['records'][str(purse)])
                    wallet[20:28]=wallet[12:20];state['records'][str(purse)]=wallet.hex()
                if fallback=='full-purse-and-bag':
                    bag=struct.unpack_from('<H',inventory,108)[0];contents=bytearray.fromhex(state['records'][str(bag)])
                    tables=runpy.run_path(str(Path(__file__).with_name('native_episode_one.py')))['segments'][15]['original']
                    weight,bulk=struct.unpack_from('<II',tables,0x454+13+4)
                    struct.pack_into('<II',contents,20,struct.unpack_from('<I',contents,12)[0]-weight,
                        struct.unpack_from('<I',contents,16)[0]-bulk)
                    state['records'][str(bag)]=contents.hex()
                native,_=self.compare(dict(operation='merchant-sale',state=state,input=dict(handle=handle,proceed=True),traceLocalAllocations=True),
                    split_multiline_messages=True)
                self.assertNotIn(str(handle),native['state']['records'])
                self.assertEqual(native['localAllocationTrace'][-1]['operation'],'free')
                self.assertEqual(native['localAllocationTrace'][-1]['handle'],handle)
                self.assertTrue(any('purse' in message.lower() for message in native['messages']))

    def test_sale_virtual_window_selection_yes_no_first_last_empty_nonempty(self):
        for proceed in (False,True):
            for empty in (False,True):
                for first in (False,True):
                    with self.subTest(proceed=proceed,empty=empty,first=first):
                        state,handle=self.junk_sale_state(6,1,True,shop=5)
                        if empty:
                            made=step(dict(operation='item-factory',state=state,input=dict(kind=16,subtype=1,mode=64,depth=4)))
                            state=made['state'];data=bytearray.fromhex(state['data'])
                            struct.pack_into('<H',data,0x52e+5*14,made['result']);state=dict(state,data=data.hex())
                        data=bytes.fromhex(state['data']);player=struct.unpack_from('<H',data,0x4dea)[0]
                        inventory=bytes.fromhex(state['records'][str(player)]);bag=struct.unpack_from('<H',inventory,108)[0]
                        raw=bytearray.fromhex(state['records'][str(bag)]);count=struct.unpack_from('<H',raw,36)[0]
                        slots=[bytes(raw[43+i*5:48+i*5]) for i in range(count)]
                        moved=next(slot for slot in slots if struct.unpack_from('<H',slot)[0]==handle)
                        slots.remove(moved);slots.insert(0,moved) if first else slots.append(moved)
                        for i,slot in enumerate(slots):raw[43+i*5:48+i*5]=slot
                        state=dict(state,records=dict(state['records'],**{str(bag):raw.hex()}))
                        native,_=self.compare(dict(operation='merchant-sale',state=state,input=dict(handle=handle,proceed=proceed)),split_multiline_messages=True)
                        after=bytes.fromhex(native['state']['data']);selected=0 if first else count-1
                        self.assertEqual(struct.unpack_from('<H',after,0x4914)[0],1 if proceed else 0)
                        self.assertEqual(struct.unpack_from('<H',after,0x4b7e)[0],0 if proceed else 65535)
                        self.assertEqual(struct.unpack_from('<H',after,0x4b6d)[0],65535 if proceed and count==1 else selected-(1 if proceed and not first else 0))

    def quantity_selection_state(self,purse=False,price=17,whole=False):
        if whole:
            state,handle=self.inventory_transfer_state(18,2)
            data=bytes.fromhex(state['data']);player=struct.unpack_from('<H',data,0x4dea)[0]
            source=struct.unpack_from('<H',bytes.fromhex(state['records'][str(player)]),108)[0]
            state=dict(state,records=dict(state['records']));raw=bytearray.fromhex(state['records'][str(handle)])
            struct.pack_into('<I',raw,2,price);state['records'][str(handle)]=raw.hex()
            return state,source,handle
        state=self.bank_state('purse-mixed' if purse else 'variable')
        data=bytes.fromhex(state['data']);player=struct.unpack_from('<H',data,0x4dea)[0]
        parent=bytes.fromhex(state['records'][str(player)])
        source=struct.unpack_from('<H',parent,113 if purse else 108)[0]
        container=bytes.fromhex(state['records'][str(source)])
        handle=struct.unpack_from('<H',container,43)[0]
        state=dict(state,records=dict(state['records']))
        raw=bytearray.fromhex(state['records'][str(handle)]);struct.pack_into('<I',raw,2,price)
        state['records'][str(handle)]=raw.hex()
        return state,source,handle

    def test_quantity_original_number_callback_bounds_prices_purse_and_parser(self):
        absent=object()
        cases=((False,absent,17),(False,None,17),(False,'0',17),(False,'24',17),(False,'23',17),
            (False,'5',17),(False,'13',0xffffffff),(False,'  +5tail',17),
            (False,'4294967297',17),(False,'-4294967295',17),(False,'-1',17),
            (False,' '*254+'12',17),(False,'0'*255+'1',17),(True,'240',0),(True,'1',0),(True,None,0))
        for purse,text,price in cases:
            with self.subTest(purse=purse,text='pending' if text is absent else text,price=price):
                state,source,handle=self.quantity_selection_state(purse,price)
                inputs=dict(handle=handle,sourceContainer=source)
                if text is not absent:inputs['quantityText']=text
                before=bytes.fromhex(state['records'][str(handle)]);quantity=struct.unpack_from('<I',before,18)[0]
                native,managed=self.compare(dict(operation='quantity-select',state=state,input=inputs),logical_heap_handles=True)
                self.assertEqual(native['oracleContract']['nativeEntry'],'1030:23b0')
                for field in ('sourceHandle','sourceContainer','purseSource','defaultText','pending','selectedHandle','removeOriginal'):
                    self.assertEqual(native['quantityDialog'][field],managed['quantityDialog'][field],field)
                selected=native['result'];self.assertEqual(native['randomDraws'],[])
                if selected and selected!=handle:
                    original=bytes.fromhex(native['state']['records'][str(handle)])
                    clone=bytes.fromhex(native['state']['records'][str(selected)])
                    count=struct.unpack_from('<I',clone,18)[0]
                    self.assertEqual(struct.unpack_from('<I',original,18)[0],quantity-count)
                    self.assertEqual(struct.unpack_from('<I',clone,2)[0],((price*count)&0xffffffff)//quantity)
                    self.assertEqual(struct.unpack_from('<I',original,2)[0],((price*(quantity-count))&0xffffffff)//quantity)
                    self.assertFalse(native['quantityDialog']['removeOriginal'])
                elif selected:
                    self.assertEqual(native['state']['records'][str(handle)],state['records'][str(handle)])
                    self.assertTrue(native['quantityDialog']['removeOriginal'])
                else:self.assertEqual(native['state']['records'],state['records'])

    def test_quantity_purse_clone_restoration_uses_original_0162_merge(self):
        for text in ('5','240'):
            with self.subTest(text=text):
                state,source,handle=self.quantity_selection_state(purse=True,price=0)
                native,managed=self.compare(dict(operation='quantity-select',state=state,
                    input=dict(handle=handle,sourceContainer=source,quantityText=text,restoreToSource=True)),logical_heap_handles=True)
                selected=native['quantityDialog']['selectedHandle']
                self.assertNotEqual(selected,handle)
                self.assertEqual(native['result'],1)
                self.assertNotIn(str(selected),native['state']['records'])
                self.assertEqual(native['state']['records'],state['records'])
                self.assertEqual(native['randomDraws'],[])
                self.assertEqual(native['result'],managed['result'])

    def test_quantity_whole_inventory_transfer_and_failed_insertion_tail(self):
        absent=object()
        for branch in ('pending','cancel','zero','tooLarge','all','partial'):
            with self.subTest(branch=branch):
                state,source,handle=self.quantity_selection_state(whole=True)
                available=struct.unpack_from('<I',bytes.fromhex(state['records'][str(handle)]),18)[0]
                text={'pending':absent,'cancel':None,'zero':'0','tooLarge':str(available+1),'all':str(available),'partial':'5'}[branch]
                inputs=dict(handle=handle,destination='hand')
                if text is not absent:inputs['quantityText']=text
                native,managed=self.compare(dict(operation='inventory-transfer',state=state,input=inputs),
                    logical_heap_handles=True,split_multiline_messages=True,normalize_actor_refresh=True,normalize_bitmap_handles=True)
                for field in ('pending','selectedHandle','removeOriginal','defaultText'):
                    self.assertEqual(native['quantityDialog'][field],managed['quantityDialog'][field],field)
                selected=native['quantityDialog']['selectedHandle']
                if selected:
                    data=bytes.fromhex(native['state']['data']);player=struct.unpack_from('<H',data,0x4dea)[0]
                    self.assertEqual(struct.unpack_from('<H',bytes.fromhex(native['state']['records'][str(player)]),78)[0],selected)
        state,source,handle=self.quantity_selection_state(whole=True)
        belt=step(dict(operation='item-factory',state=state,input=dict(kind=15,subtype=3,mode=64,depth=3,attachToBag=True)))
        state=step(dict(operation='equipment-transfer',state=belt['state'],input=dict(activate=True,slot=4,handle=belt['result'])))['state']
        occupied=step(dict(operation='item-factory',state=state,input=dict(kind=1,subtype=0,mode=64,depth=3,attachToContainer=belt['result'],containerSlot=0)))
        state=occupied['state']
        native,_=self.compare(dict(operation='inventory-transfer',state=state,input=dict(handle=handle,destination='belt',slot=0,quantityText='5')),
            logical_heap_handles=True,split_multiline_messages=True,normalize_actor_refresh=True,normalize_bitmap_handles=True)
        bag=bytes.fromhex(native['state']['records'][str(source)]);count=struct.unpack_from('<H',bag,36)[0]
        self.assertEqual(struct.unpack_from('<H',bag,43+(count-1)*5)[0],native['quantityDialog']['selectedHandle'])

    def test_quantity_fixed_source_failed_insert_retains_detached_split_and_cost(self):
        for source_kind in ('hand','belt'):
            with self.subTest(source_kind=source_kind):
                state,handle=self.inventory_transfer_state(18,2,with_belt=source_kind=='belt')
                quantity=struct.unpack_from('<I',bytes.fromhex(state['records'][str(handle)]),18)[0]
                hold=dict(handle=handle,destination=source_kind,quantityText=str(quantity))
                if source_kind=='belt':hold['slot']=1
                state=step(dict(operation='inventory-transfer',state=state,input=hold))['state']
                data=bytes.fromhex(state['data']);player=struct.unpack_from('<H',data,0x4dea)[0]
                root=bytes.fromhex(state['records'][str(player)]);bag=struct.unpack_from('<H',root,108)[0]
                owner=player if source_kind=='hand' else struct.unpack_from('<H',root,63)[0]
                source_slot=7 if source_kind=='hand' else 1
                self.assertEqual(struct.unpack_from('<H',bytes.fromhex(state['records'][str(owner)]),43+source_slot*5)[0],handle)
                state=dict(state,records=dict(state['records']));full=bytearray.fromhex(state['records'][str(bag)])
                struct.pack_into('<II',full,20,0,0);state['records'][str(bag)]=full.hex()
                before_clock=struct.unpack_from('<I',data,0x3cfa)[0]
                native,managed=self.compare(dict(operation='inventory-transfer',state=state,input=dict(handle=handle,destination='bag',quantityText='5')),
                    logical_heap_handles=True,split_multiline_messages=True,normalize_actor_refresh=True,normalize_bitmap_handles=True)
                selected=native['quantityDialog']['selectedHandle']
                self.assertNotEqual(selected,handle);self.assertIn(str(selected),native['state']['records'])
                self.assertEqual(struct.unpack_from('<I',bytes.fromhex(native['state']['records'][str(handle)]),18)[0],quantity-5)
                self.assertEqual(struct.unpack_from('<H',bytes.fromhex(native['state']['records'][str(owner)]),43+source_slot*5)[0],handle)
                bag_after=bytes.fromhex(native['state']['records'][str(bag)])
                self.assertNotIn(selected,[struct.unpack_from('<H',bag_after,43+j*5)[0] for j in range(struct.unpack_from('<H',bag_after,36)[0])])
                cost=(50 if source_kind=='hand' else 100)*struct.unpack_from('<H',data,0x4d16)[0]//struct.unpack_from('<H',data,0x4d14)[0]
                self.assertEqual(struct.unpack_from('<I',bytes.fromhex(native['state']['data']),0x3cfa)[0]-before_clock,max(1,cost)&65535)
                self.assertTrue(any("It's too heavy" in text for text in native['messages']))
                self.assertEqual(native['randomDraws'],managed['randomDraws'])

    def test_quantity_split_precedes_sale_refusal_and_no_decision(self):
        for quantity_variant in (False,True):
            for proceed in (False,True):
                with self.subTest(quantity_variant=quantity_variant,proceed=proceed):
                    state,handle=self.junk_sale_state(6 if quantity_variant else 18,1,True)
                    state=dict(state,records=dict(state['records']))
                    if quantity_variant:
                        # Mechanical branch input, not a claim the original random
                        # factory produces quantity Daggers. Header/layout are retained;
                        # native quantity flag controls the independent dialog operator.
                        raw=bytearray.fromhex(state['records'][str(handle)]);raw[9]|=8
                        struct.pack_into('<I',raw,18,23);struct.pack_into('<I',raw,2,23000)
                        state['records'][str(handle)]=raw.hex()
                    old_quantity=struct.unpack_from('<I',bytes.fromhex(state['records'][str(handle)]),18)[0]
                    native,managed=self.compare(dict(operation='merchant-sale',state=state,input=dict(handle=handle,proceed=proceed,quantityText='5')),
                        logical_heap_handles=True,split_multiline_messages=True,normalize_actor_refresh=True,normalize_bitmap_handles=True)
                    selected=native['quantityDialog']['selectedHandle']
                    self.assertNotEqual(selected,handle)
                    self.assertEqual(struct.unpack_from('<I',bytes.fromhex(native['state']['records'][str(handle)]),18)[0],old_quantity-5)
                    if not quantity_variant or not proceed:
                        # Native does not silently restore/free an already accepted
                        # split when the later merchant refuses or user declines.
                        self.assertIn(str(selected),native['state']['records'])
                    else:self.assertNotIn(str(selected),native['state']['records'])
                    if not quantity_variant:self.assertIn("We don't buy those...",native['messages'])
                    else:self.assertTrue(any('Take it?' in text for text in native['messages']))
                    self.assertEqual(native['quantityDialog']['selectedHandle'],managed['quantityDialog']['selectedHandle'])

    def test_container_empty_sale_predicate_matches_native_purse_alias_and_wrap(self):
        source=self.traces[0]['before']
        data=bytes.fromhex(source['data'])
        player=bytes.fromhex(source['records'][str(struct.unpack_from('<H',data,0x4dea)[0])])
        purse=struct.unpack_from('<H',player,113)[0]
        for quantities,missing,count,alias in (
                ((0,0,0,0),(),4,0),((1,0,0,0),(),4,0),
                ((0xfffffff6,1,0,0),(),4,0),((0xffffffff,0xffffffff,0xffffffff,0xffffffff),(),4,0),
                ((0,0,0,0),(0,1,2,3),4,0),((0,0,0,0),(0,),4,1),
                ((0,0,0,0),(),0,0),((0,0,0,1),(),0,0)):
            with self.subTest(quantities=quantities,missing=missing,count=count,alias=alias):
                state=dict(source,records=dict(source['records']))
                raw=bytearray.fromhex(state['records'][str(purse)])
                struct.pack_into('<H',raw,36,count)
                for slot,quantity in enumerate(quantities):
                    coin=struct.unpack_from('<H',raw,43+slot*5)[0]
                    record=bytearray.fromhex(state['records'][str(coin)])
                    struct.pack_into('<I',record,18,quantity)
                    state['records'][str(coin)]=record.hex()
                    if slot in missing:struct.pack_into('<H',raw,43+slot*5,0)
                ds=bytearray(data);struct.pack_into('<H',ds,0,0);struct.pack_into('<I',ds,18,alias)
                state['records'][str(purse)]=raw.hex();state['data']=ds.hex()
                native,_=self.compare(dict(operation='container-empty',state=state,input=dict(handle=purse)))
                expected=sum((alias if i in missing else q)*10**i for i,q in enumerate(quantities))&0xffffffff
                self.assertEqual(native['result'],int(expected==0))
                self.assertEqual(native['randomDraws'],[])

    def test_currency_callers_preserve_or_refresh_native_cached_load(self):
        # Each whole native currency helper starts from the same existing native
        # record shape. A deliberately stale cached factor distinguishes callers
        # which ignore044a's PLAYER flag from179a's explicit1ce4 refresh.
        for mode,amount,index,variant in (
                ('pay',1,0,'ordinary'),('pay',27,0,'ordinary'),
                ('credit',1,0,'ordinary'),('credit',9,1,'ordinary'),
                ('credit',999,2,'ordinary'),('credit',1,0,'weightless'),
                ('credit',9,0,'full-purse'),('credit',9,0,'no-purse'),
                ('collect',5,0,'ordinary'),('collect',100,1,'ordinary'),
                ('collect',5,0,'weightless')):
            with self.subTest(mode=mode,amount=amount,index=index,variant=variant):
                source=self.traces[0]['before']
                state=dict(source,records=dict(source['records']),nextHandle=max(map(int,source['records']))+2)
                if (mode,amount) in (('pay',27),('credit',999)):
                    pd=bytes.fromhex(state['data']);pr=bytes.fromhex(state['records'][str(struct.unpack_from('<H',pd,0x4dea)[0])]);br=bytes.fromhex(state['records'][str(struct.unpack_from('<H',pr,108)[0])])
                    leather=next(struct.unpack_from('<H',br,43+i*5)[0] for i in range(struct.unpack_from('<H',br,36)[0])
                        if bytes.fromhex(state['records'][str(struct.unpack_from('<H',br,43+i*5)[0])])[:2]==bytes((7,1)))
                    state=step(dict(operation='equipment-transfer',state=state,input=dict(activate=True,slot=0,handle=leather)))['state']
                    made=step(dict(operation='item-factory',state=state,input=dict(kind=7,subtype=3,mode=64,depth=4,attachToBag=True)))
                    state=made['state']
                    pd=bytes.fromhex(state['data']);pr=bytes.fromhex(state['records'][str(struct.unpack_from('<H',pd,0x4dea)[0])]);br=bytes.fromhex(state['records'][str(struct.unpack_from('<H',pr,108)[0])])
                    self.assertIn(made['result'],[struct.unpack_from('<H',br,43+i*5)[0] for i in range(struct.unpack_from('<H',br,36)[0])])
                data=bytearray.fromhex(state['data']);player=struct.unpack_from('<H',data,0x4dea)[0]
                inventory=bytearray.fromhex(state['records'][str(player)])
                if (mode,amount) in (('pay',27),('credit',999)):
                    self.assertGreaterEqual(struct.unpack_from('<I',inventory,12)[0],struct.unpack_from('<I',inventory,20)[0]//2)
                purse=struct.unpack_from('<H',inventory,113)[0]
                wallet=bytearray.fromhex(state['records'][str(purse)])
                coin=struct.unpack_from('<H',wallet,43+index*5)[0]
                struct.pack_into('<H',data,0x4d18,321)
                if variant=='weightless':wallet[9]|=0x10
                if variant=='full-purse':
                    struct.pack_into('<II',wallet,20,struct.unpack_from('<I',wallet,12)[0],struct.unpack_from('<I',wallet,16)[0])
                if variant=='no-purse':struct.pack_into('<H',inventory,113,0)
                state['records'][str(player)]=inventory.hex();state['records'][str(purse)]=wallet.hex();state['data']=data.hex()
                inputs=dict(mode=mode,amount=amount)
                if mode=='credit':inputs['index']=index
                if mode=='collect':
                    raw=bytearray.fromhex(state['records'][str(coin)]);struct.pack_into('<I',raw,18,amount)
                    incoming=state['nextHandle'];state['nextHandle']+=2;state['records'][str(incoming)]=raw.hex()
                    inputs=dict(mode=mode,handle=incoming)
                native,_=self.compare(dict(operation='currency-change',state=state,input=inputs))
                result=bytes.fromhex(native['state']['data'])
                self.assertEqual(native['randomDraws'],[])
                if mode=='pay' or mode=='credit' and variant not in ('no-purse','full-purse'):
                    self.assertEqual(struct.unpack_from('<H',result,0x4d18)[0],321)
                else:self.assertNotEqual(struct.unpack_from('<H',result,0x4d18)[0],321)

    def bank_state(self, variant):
        source=self.traces[0]['before']
        state=dict(source,records=dict(source['records']),nextHandle=max(map(int,source['records']))+2)
        data=bytearray.fromhex(state['data']);player=struct.unpack_from('<H',data,0x4dea)[0]
        inventory=bytearray.fromhex(state['records'][str(player)])
        bag=struct.unpack_from('<H',inventory,108)[0]
        def allocate(raw):
            handle=state['nextHandle'];state['nextHandle']+=2
            state['records'][str(handle)]=bytes(raw).hex();return handle
        def coin(denomination,quantity):
            raw=bytearray(22);raw[0]=18;raw[1]=denomination;raw[9]=9;raw[10]=0x10
            struct.pack_into('<I',raw,18,quantity);return allocate(raw)
        if variant=='purse-mixed':
            purse=struct.unpack_from('<H',inventory,113)[0]
            wallet=bytearray.fromhex(state['records'][str(purse)])
            difference=0
            for index,quantity in enumerate((240,13,29,7)):
                handle=struct.unpack_from('<H',wallet,43+index*5)[0]
                raw=bytearray.fromhex(state['records'][str(handle)])
                difference+=quantity-struct.unpack_from('<I',raw,18)[0]
                struct.pack_into('<I',raw,18,quantity);state['records'][str(handle)]=raw.hex()
            for raw in (wallet,inventory):
                for offset in (12,16):struct.pack_into('<I',raw,offset,struct.unpack_from('<I',raw,offset)[0]+difference)
            state['records'][str(purse)]=wallet.hex();state['records'][str(player)]=inventory.hex()
        elif variant!='original':
            # Native quantity records and native container layout, varied in memory.
            # No captured route, state fixture or native output is generated.
            c1,c2=coin(1,7),coin(4,257)
            nested=bytearray.fromhex(state['records'][str(bag)])
            nested=nested[:40]+bytearray(20);nested[9]=(nested[9]&~0x40)|(0x40 if variant=='fixed' else 0)
            if variant=='weightless':nested[9]|=0x10
            if variant=='bulkless':nested[9]|=0x20
            struct.pack_into('<H',nested,10,bag)
            slots=[c1,0,c2,0] if variant=='fixed' else [c1,c2]
            struct.pack_into('<HH',nested,36,len(slots),4)
            struct.pack_into('<II',nested,12,1264,1264)
            for index,handle in enumerate(slots):struct.pack_into('<H',nested,43+index*5,handle)
            child=allocate(nested)
            previous_bag=bytes.fromhex(state['records'][str(bag)])
            outer=bytearray(previous_bag[:40])+bytearray(15)
            struct.pack_into('<HH',outer,36,3,3)
            struct.pack_into('<II',outer,12,1054 if variant=='weightless' else 2318,1054 if variant=='bulkless' else 2318)
            for index,handle in enumerate((coin(2,23),child,coin(3,31))):struct.pack_into('<H',outer,43+index*5,handle)
            state['records'][str(bag)]=outer.hex()
            struct.pack_into('<H',inventory,43,coin(4,37))
            for offset in (12,16):
                total=struct.unpack_from('<I',inventory,offset)[0]+struct.unpack_from('<I',outer,offset)[0]-struct.unpack_from('<I',previous_bag,offset)[0]+37
                struct.pack_into('<I',inventory,offset,total)
            if variant=='purse-nested':
                purse=struct.unpack_from('<H',inventory,113)[0]
                purse_record=bytearray.fromhex(state['records'][str(purse)])
                struct.pack_into('<H',inventory,113,0)
                struct.pack_into('<H',purse_record,10,child);state['records'][str(purse)]=purse_record.hex()
                struct.pack_into('<H',nested,36,3);struct.pack_into('<H',nested,53,purse)
                for offset in (12,16):
                    amount=struct.unpack_from('<I',purse_record,offset)[0]
                    struct.pack_into('<I',nested,offset,struct.unpack_from('<I',nested,offset)[0]+amount)
                    struct.pack_into('<I',outer,offset,struct.unpack_from('<I',outer,offset)[0]+amount)
                state['records'][str(child)]=nested.hex();state['records'][str(bag)]=outer.hex()
                self.assertEqual(struct.unpack_from('<H',purse_record,10)[0],child)
            state['records'][str(player)]=inventory.hex()
            self.assertEqual(struct.unpack_from('<H',nested,10)[0],bag)
            self.assertEqual(struct.unpack_from('<H',outer,10)[0],player)
        if variant=='wrap':struct.pack_into('<I',data,0x4c62,0xfffffff0)
        struct.pack_into('<H',data,0x5ae,0xffff)
        state['data']=data.hex();return state

    def temple_entry_state(self, full=False, due=False, blocked=False):
        state=self.bank_state('purse-mixed');data=bytearray.fromhex(state['data'])
        x,y=data[0x4d1d],data[0x4d1c];clock=struct.unpack_from('<I',data,0x3cfa)[0]
        roster=bytes.fromhex(state['records'][str(struct.unpack_from('<H',data,0x4eba)[0])])
        for i in range(struct.unpack_from('<H',roster)[0]):
            handle=struct.unpack_from('<H',roster,4+i*2)[0];actor=bytearray.fromhex(state['records'][str(handle)])
            struct.pack_into('<I',actor,14,clock+(1 if due else 10000));state['records'][str(handle)]=actor.hex()
        index=next(i for i in range(1,256) if struct.unpack_from('<H',data,0x4960+i*2)[0]==0)
        handle=state['nextHandle'];state['nextHandle']+=2
        obj=bytearray(8);obj[5]=5<<2;obj[6:8]=bytes((y,x+1))
        state['records'][str(handle)]=obj.hex();struct.pack_into('<H',data,0x4960+index*2,handle)
        data[0xce2+(y*64+x+1)*3:0xce2+(y*64+x+1)*3+3]=bytes((1,5,index))
        data[0xce2+(y*64+x)*3:0xce2+(y*64+x)*3+3]=bytes((1,4,0))
        maximum=struct.unpack_from('<H',data,0x4cfe)[0]
        struct.pack_into('<H',data,0x4cfc,maximum+1 if full=='over' else maximum if full else maximum-1)
        struct.pack_into('<H',data,0x508,int(blocked));data[0x4eb6]=1
        state['data']=data.hex();return state

    def test_temple_original_init_exit_paid_healing_and_return_scheduler(self):
        for full,due,blocked,services,close in ((False,False,False,[],False),(True,False,False,[],False),
                (False,False,False,[],True),(False,True,False,[],True),(False,True,True,[],True),
                (False,False,False,[0xcc],True),(False,False,False,[0xcd],True),
                (False,False,False,[0xce],True),(False,False,False,[0xcf],True),
                (False,False,False,[0xcc,0xcc],False),('over',False,False,[0xcc],True)):
            with self.subTest(full=full,due=due,blocked=blocked,services=services,close=close):
                state=self.temple_entry_state(full,due,blocked)
                request=dict(operation='church-visit',state=state,input=dict(action=3,services=services,close=close,
                    animationClockCentiseconds=list(range(0,102400,100))))
                native,managed=self.compare(request,split_multiline_messages=True)
                before=bytes.fromhex(state['data']);after=bytes.fromhex(native['state']['data'])
                if not blocked:
                    self.assertEqual(native['templeDialog']['selectedService'],services[-1] if services else 0xd0 if full is True else 0xcc)
                    self.assertEqual(native['templeDialog']['wholeCallerCompleted'],close)
                    if not close:
                        self.assertEqual(after[0x3cfa:0x3cfe],before[0x3cfa:0x3cfe])
                        self.assertEqual(after[0x32c:0x32e],before[0x32c:0x32e])
                if services:
                    self.assertEqual(len(native['randomDraws']),300*len(services))
                    self.assertEqual(native['nativeAnimationClockCalls'],2*len(services))
                    self.assertEqual(len(native['messages']),len(services))

    def test_temple_poison_cure_keeps_initialized_control_and_native_animation(self):
        state=self.temple_entry_state();data=bytearray.fromhex(state['data'])
        handle=state['nextHandle'];state['nextHandle']+=2
        state['records'][str(handle)]=struct.pack('<7H',1,1,8,32,1,2,3).hex()
        struct.pack_into('<H',data,0x504,handle);state['data']=data.hex()
        native,_=self.compare(dict(operation='church-visit',state=state,input=dict(action=3,close=False,
            services=[0xd1,0xd1],animationClockCentiseconds=[0,40,100,400,500])))
        self.assertEqual(len(native['randomDraws']),900)
        self.assertEqual(native['nativeAnimationClockCalls'],5)
        self.assertEqual(bytes.fromhex(native['state']['data'])[0x504:0x508],bytes(4))
        self.assertIn(0xd1,native['templeDialog']['enabledServices'])

    def test_temple_nonanimated_services_and_confirmation(self):
        def attribute_drain(state,flags):
            data=bytearray.fromhex(state['data'])
            struct.pack_into('<5H',data,0x4e1e,1,4,0xffff,flags,0)
            state['data']=data.hex()
            return step(dict(operation='player-expiry',state=state,input=dict(elapsed=1)))['state']
        for service in (0xd2,0xd3,0xd7):
            with self.subTest(service=service):
                state=self.temple_entry_state()
                if service==0xd3:state=attribute_drain(state,4)
                if service==0xd7:state=step(dict(operation='health-effect',state=state,input=dict(mode=0,flags=5,parameter=0xfffd)))['state']
                native,_=self.compare(dict(operation='church-visit',state=state,
                    input=dict(action=3,services=[service],close=False)))
                self.assertEqual(native['nativeAnimationClockCalls'],0)
        state=attribute_drain(self.temple_entry_state(),2)
        for confirmations in ([],[False],[True],[False,True]):
            with self.subTest(confirmations=confirmations):
                services=[0xd3]*max(1,len(confirmations))
                native,managed=self.compare(dict(operation='church-visit',state=state,input=dict(
                    action=3,services=services,confirmations=confirmations,close=False)))
                self.assertEqual(native['templeDialog']['confirmationPending'],not confirmations)
                self.assertEqual(native['randomDraws'],[])
                self.assertEqual(0xd3 in native['templeDialog']['enabledServices'],not any(confirmations))

    def test_temple_remove_curse_original_nested_selector_callbacks(self):
        def prepared(with_targets):
            state=self.temple_entry_state();data=bytes.fromhex(state['data'])
            player=struct.unpack_from('<H',data,0x4dea)[0];root=bytes.fromhex(state['records'][str(player)])
            weapon=struct.unpack_from('<H',root,53)[0]
            if not with_targets:return state,[]
            made=step(dict(operation='item-factory',state=state,input=dict(kind=15,subtype=3,mode=64,depth=3,attachToBag=True)))
            state=step(dict(operation='equipment-transfer',state=made['state'],input=dict(activate=True,slot=4,handle=made['result'])))['state']
            belt_item=step(dict(operation='item-factory',state=state,input=dict(kind=1,subtype=0,mode=64,depth=3,attachToBag=True)))
            state=step(dict(operation='inventory-transfer',state=belt_item['state'],input=dict(handle=belt_item['result'],destination='belt',slot=1)))['state']
            bag_item=step(dict(operation='item-factory',state=state,input=dict(kind=1,subtype=0,mode=64,depth=3,attachToBag=True)))
            state=dict(bag_item['state'],records=dict(bag_item['state']['records']))
            handles=[weapon,belt_item['result'],bag_item['result']]
            for handle in handles:
                raw=bytearray.fromhex(state['records'][str(handle)]);raw[9]=(raw[9]&~7)|5;state['records'][str(handle)]=raw.hex()
            # Known cursed nested contents and unknown cursed direct children
            # are excluded by the original mode25 traversal/known-bit predicate.
            box=step(dict(operation='item-factory',state=state,input=dict(kind=16,subtype=1,mode=64,depth=3,attachToBag=True)))
            state=step(dict(operation='inventory-transfer',state=box['state'],input=dict(handle=box['result'],destination='hand')))['state']
            nested=step(dict(operation='item-factory',state=state,input=dict(kind=1,subtype=0,mode=64,depth=3,attachToBag=True)))
            state=step(dict(operation='inventory-transfer',state=nested['state'],input=dict(handle=nested['result'],destination='hand')))['state']
            box_record=bytes.fromhex(state['records'][str(box['result'])])
            self.assertEqual(struct.unpack_from('<HH',box_record,36),(1,1))
            self.assertEqual(struct.unpack_from('<H',box_record,43)[0],nested['result'])
            state=step(dict(operation='inventory-transfer',state=state,input=dict(handle=box['result'],destination='bag')))['state']
            unknown=step(dict(operation='item-factory',state=state,input=dict(kind=1,subtype=0,mode=64,depth=3,attachToBag=True)))
            state=dict(unknown['state'],records=dict(unknown['state']['records']))
            for handle,flags in ((nested['result'],5),(unknown['result'],4)):
                raw=bytearray.fromhex(state['records'][str(handle)]);raw[9]=(raw[9]&~7)|flags;state['records'][str(handle)]=raw.hex()
            return state,handles
        for populated,choices,services,close in ((False,[],[0xd0],False),(False,[None],[0xd0],True),
                (True,[],[0xd0],False),(True,[None],[0xd0],False),(True,[None],[0xd0],True),
                (True,[0],[0xd0],True),(True,[1],[0xd0],True),(True,[2],[0xd0],False),
                (True,[0,0],[0xd0,0xd0],True)):
            with self.subTest(populated=populated,choices=choices,close=close):
                state,handles=prepared(populated)
                native,managed=self.compare(dict(operation='church-visit',state=state,input=dict(action=3,
                    services=services,close=close,removeCurseSelections=choices)),
                    logical_heap_handles=True,split_multiline_messages=True,
                    normalize_bitmap_handles=True,normalize_actor_refresh=True)
                dialog=native['templeDialog'];pending=not choices
                self.assertEqual(dialog['removeCursePending'],pending)
                self.assertEqual(struct.unpack_from('<H',bytes.fromhex(native['state']['data']),0x3d66)[0],25 if pending else 0)
                observed=dialog['removeCurseEligibleHandles'] if pending else dialog['removeCurseSelectors'][0]['eligibleHandles']
                self.assertEqual(observed,handles)
                native_selector = dict(eligibleHandles=dialog['removeCurseEligibleHandles'],entries=dialog['removeCurseEntries']) if pending else dialog['removeCurseSelectors'][-1]
                managed_targets=managed['churchRemoveCurseTargets']
                self.assertEqual([target['Handle'] for target in managed_targets],native_selector['eligibleHandles'])
                self.assertEqual([target['Name'] for target in managed_targets],native_selector['entries'])
                for selection in dialog['removeCurseSelectors']:
                    if selection['result']:
                        self.assertEqual(bytes.fromhex(native['state']['records'][str(selection['result'])])[9]&7,7)
                self.assertIsNone(managed.get('unsupported'))
        state,_=prepared(False)
        for invalid in ([True],[-1],[65536],[0]):
            with self.subTest(invalid=invalid),self.assertRaisesRegex(ValueError,'selection|index'):
                step(dict(operation='church-visit',state=state,input=dict(action=3,services=[0xd0],close=False,removeCurseSelections=invalid)))

    def test_temple_attribute_questions_all_four_services_and_funds(self):
        for attribute in range(4):
            for proceed,funded in ((False,True),(True,True),(True,False)):
                with self.subTest(attribute=attribute,proceed=proceed,funded=funded):
                    state=self.temple_entry_state();data=bytearray.fromhex(state['data'])
                    if not funded:
                        state=step(dict(operation='bank-deposit',state=state,input={}))['state']
                        data=bytearray.fromhex(state['data'])
                    struct.pack_into('<5H',data,0x4e1e,1,4+attribute,0xfffc,2,0)
                    if not funded:struct.pack_into('<I',data,0x4c62,0)
                    state['data']=data.hex()
                    state=step(dict(operation='player-expiry',state=state,input=dict(elapsed=1)))['state']
                    native,_=self.compare(dict(operation='church-visit',state=state,input=dict(
                        action=3,services=[0xd3+attribute],confirmations=[proceed],close=True)))
                    after=bytes.fromhex(native['state']['data'])
                    self.assertEqual(after[0x4cf4+attribute],0 if proceed and funded else 252)
                    self.assertTrue(native['templeDialog']['wholeCallerCompleted'])

    def test_temple_attribute_confirmation_exact_payment_and_positive_modifier(self):
        for modifier4 in (0,3):
            for attribute in range(4):
                with self.subTest(attribute=attribute,modifier4=modifier4):
                    state=step(dict(operation='bank-deposit',state=self.temple_entry_state(),input={}))['state']
                    data=bytearray.fromhex(state['data'])
                    struct.pack_into('<I',data,0x4c62,3000)
                    struct.pack_into('<5H',data,0x4e1e,1,4+attribute,0xfffc,2,0)
                    state['data']=data.hex()
                    state=step(dict(operation='player-expiry',state=state,input=dict(elapsed=1)))['state']
                    if modifier4:
                        data=bytearray.fromhex(state['data'])
                        struct.pack_into('<5H',data,0x4e1e,1,4+attribute,modifier4,4,0)
                        state['data']=data.hex()
                        state=step(dict(operation='player-expiry',state=state,input=dict(elapsed=1)))['state']
                    native,_=self.compare(dict(operation='church-visit',state=state,input=dict(action=3,
                        services=[0xd3+attribute],confirmations=[True] if modifier4==0 else [],close=True)))
                    after=bytes.fromhex(native['state']['data'])
                    self.assertEqual(after[0x4cf4+attribute],0)
                    self.assertEqual(after[0x4cf0+attribute],modifier4)
                    self.assertEqual(struct.unpack_from('<I',after,0x4c62)[0],0)

    def test_bank_deposit_native_nested_fixed_variable_purses_and_wrap(self):
        for variant in ('original','purse-mixed','variable','fixed','purse-nested','weightless','bulkless','wrap'):
            with self.subTest(variant=variant):
                native,_=self.compare(dict(operation='bank-deposit',state=self.bank_state(variant),input={}))
                self.assertEqual(native['randomDraws'],[])
                # A second deposit has no remaining loose currency or purse quantities.
                again,_=self.compare(dict(operation='bank-deposit',state=native['state'],input={}))
                self.assertEqual(bytes.fromhex(again['state']['data'])[:0x6000],bytes.fromhex(native['state']['data'])[:0x6000])
                self.assertEqual(again['state']['records'],native['state']['records'])
                self.assertEqual(again['state']['nextHandle'],native['state']['nextHandle'])

    def test_bank_visit_yes_no_blocked_native_return_scheduler(self):
        for proceed,blocked,due,stale_load in ((False,False,False,False),(True,False,False,False),(True,True,False,False),(False,False,True,False),(True,False,True,False),(True,True,True,False),(False,False,False,True),(True,False,False,True)):
            with self.subTest(proceed=proceed,blocked=blocked,due=due,stale_load=stale_load):
                state=self.bank_state('purse-mixed');data=bytearray.fromhex(state['data'])
                x,y=data[0x4d1d],data[0x4d1c]
                registry=struct.unpack_from('<H',data,0x4eba)[0]
                actors=bytes.fromhex(state['records'][str(registry)])
                clock=struct.unpack_from('<I',data,0x3cfa)[0]
                for i in range(struct.unpack_from('<H',actors)[0]):
                    handle=struct.unpack_from('<H',actors,4+i*2)[0]
                    actor=bytearray.fromhex(state['records'][str(handle)])
                    struct.pack_into('<I',actor,14,clock+(1 if due else 10000));state['records'][str(handle)]=actor.hex()
                index=next(i for i in range(1,256) if struct.unpack_from('<H',data,0x4960+i*2)[0]==0)
                handle=state['nextHandle'];state['nextHandle']+=2
                obj=bytearray(8);obj[5]=2<<2;obj[6:8]=bytes((y,x+1))
                state['records'][str(handle)]=obj.hex();struct.pack_into('<H',data,0x4960+index*2,handle)
                offset=0xce2+(y*64+x+1)*3;data[offset:offset+3]=bytes((1,5,index))
                origin=0xce2+(y*64+x)*3;data[origin:origin+3]=bytes((1,4,0))
                struct.pack_into('<H',data,0x508,int(blocked));data[0x4eb6]=1
                if stale_load:struct.pack_into('<H',data,0x4d18,321)
                state['data']=data.hex()
                native,_=self.compare(dict(operation='bank-visit',state=state,input=dict(action=3,proceed=proceed)),split_multiline_messages=True)
                after=bytes.fromhex(native['state']['data'])
                if due:
                    # Native scheduling runs BEFORE the queued return: the nearby
                    # warrior occupies the vacated origin, so return becomes combat.
                    self.assertEqual((after[0x4d1d],after[0x4d1c]),(x+1,y))
                    self.assertGreater(after[origin+2],0)
                    self.assertGreater(len(native['randomDraws']),0)
                else:self.assertEqual((after[0x4d1d],after[0x4d1c]),(x,y))
                self.assertEqual(struct.unpack_from('<H',after,0x5ae)[0],0xffff)
                if not due:
                    self.assertEqual(native['randomDraws'],[])
                    self.assertEqual(len(native['messages']),1 if blocked or not proceed else 2)
                self.assertEqual(struct.unpack_from('<I',after,0x4c62)[0]!=struct.unpack_from('<I',data,0x4c62)[0],proceed and not blocked)
                if stale_load:
                    factor=50 if proceed else 321
                    self.assertEqual(struct.unpack_from('<H',after,0x4d18)[0],factor)
                    numerator,denominator=struct.unpack_from('<HH',data,0x4d14)
                    per_step=(50*factor//100)*denominator//numerator
                    self.assertEqual(struct.unpack_from('<I',after,0x3cfa)[0],clock+2*per_step)

    def test_blocked_retail_schedules_entry_before_queued_return_with_due_actors(self):
        for event in (6,16,17,18):
            with self.subTest(event=event):
                state=self.bank_state('purse-mixed');data=bytearray.fromhex(state['data'])
                x,y=data[0x4d1d],data[0x4d1c];clock=struct.unpack_from('<I',data,0x3cfa)[0]
                registry=bytes.fromhex(state['records'][str(struct.unpack_from('<H',data,0x4eba)[0])])
                for i in range(struct.unpack_from('<H',registry)[0]):
                    handle=struct.unpack_from('<H',registry,4+i*2)[0]
                    actor=bytearray.fromhex(state['records'][str(handle)])
                    struct.pack_into('<I',actor,14,clock+1);state['records'][str(handle)]=actor.hex()
                index=next(i for i in range(1,256) if struct.unpack_from('<H',data,0x4960+i*2)[0]==0)
                handle=state['nextHandle'];state['nextHandle']+=2
                obj=bytearray(8);obj[5]=event<<2;obj[6:8]=bytes((y,x+1))
                state['records'][str(handle)]=obj.hex();struct.pack_into('<H',data,0x4960+index*2,handle)
                origin=0xce2+(y*64+x)*3;data[origin:origin+3]=bytes((1,4,0))
                data[origin+3:origin+6]=bytes((1,5,index));struct.pack_into('<H',data,0x508,1)
                data[0x4eb6]=1;state['data']=data.hex()
                native,_=self.compare(dict(operation='queued-movement',state=state,input=dict(action=3)),split_multiline_messages=True)
                after=bytes.fromhex(native['state']['data'])
                self.assertEqual((after[0x4d1d],after[0x4d1c]),(x+1,y))
                self.assertGreater(after[origin+2],0)
                self.assertGreater(len(native['randomDraws']),0)
                self.assertIn('The charge around you prevents entry!',native['messages'])
                self.assertEqual(native['postedMessages'],[])
                self.assertEqual(struct.unpack_from('<H',after,0x5ae)[0],65535)

    def test_retail_event_dispatch_stock_and_native_default_twelve(self):
        for event, shop in ((1,2),(3,0),(4,1),(15,4),(16,5),(17,6),(18,7),(12,None)):
            for blocked in (False, True):
                with self.subTest(event=event, blocked=blocked):
                    source=self.traces[0]['before']
                    state=dict(source, records=dict(source['records']))
                    data=bytearray.fromhex(source['data'])
                    x,y=data[0x4d1d],data[0x4d1c]
                    self.assertLess(x+1,struct.unpack_from('<H',data,0x482)[0])
                    registry=struct.unpack_from('<H',data,0x4eba)[0]
                    entity_list=bytes.fromhex(state['records'][str(registry)])
                    clock=struct.unpack_from('<I',data,0x3cfa)[0]
                    for i in range(struct.unpack_from('<H',entity_list)[0]):
                        actor=struct.unpack_from('<H',entity_list,4+i*2)[0]
                        rec=bytearray.fromhex(state['records'][str(actor)])
                        struct.pack_into('<I',rec,14,clock+10000)
                        state['records'][str(actor)]=rec.hex()
                    index=next(i for i in range(1,256) if struct.unpack_from('<H',data,0x4960+i*2)[0]==0)
                    handle=state['nextHandle'];state['nextHandle']=handle+2
                    state['records'][str(handle)]=bytes((0,0,0,0,0,event<<2,0,0)).hex()
                    struct.pack_into('<H',data,0x4960+index*2,handle)
                    origin=0xce2+(y*64+x)*3;target=origin+3
                    data[origin:origin+3]=bytes((1,0,0));data[target:target+3]=bytes((1,1,index))
                    data[0x4d1e:0x4d20]=bytes((y,x))
                    struct.pack_into('<H',data,0x5ae,0xffff)
                    struct.pack_into('<H',data,0x508,int(blocked))
                    # Browser inventory has no Win16 HWND. Supply an existing presentation
                    # window in both component inputs; no native object-list registry rows.
                    struct.pack_into('<HH',data,0x4d88,1,0)
                    struct.pack_into('<H',data,0x4cbc,0)
                    data[0x4eb6]=1
                    state['data']=data.hex()
                    native,managed=self.compare(dict(operation='queued-movement',state=state,input={'action':3}),
                                                split_multiline_messages=True)
                    after=bytes.fromhex(native['state']['data'])
                    if shop is None or blocked:
                        self.assertEqual(struct.unpack_from('<H',after,0x5ae)[0],0xffff)
                        self.assertEqual(native['postedMessages'],[])
                        if blocked and shop is not None:
                            self.assertIn('The charge around you prevents entry!',native['messages'])
                    else:
                        self.assertEqual(struct.unpack_from('<H',after,0x5ae)[0],shop)
                        self.assertEqual(after[0x4eb6],2)
                        self.assertEqual([(v['message'],v['command']) for v in native['postedMessages']],[(0x111,0x68)])
                        self.assertNotEqual(struct.unpack_from('<H',after,0x52c+shop*14)[0],0)
                        if shop!=2:self.assertNotEqual(struct.unpack_from('<H',after,0x52e+shop*14)[0],0)
                        closed,_=self.compare(dict(operation='merchant-close',state=native['state'],input={}),
                                              split_multiline_messages=True)
                        closed_data=bytes.fromhex(closed['state']['data'])
                        self.assertEqual(struct.unpack_from('<H',closed_data,0x5ae)[0],0xffff)
                        self.assertEqual((closed_data[0x4d1d],closed_data[0x4d1c]),(x,y))
                        reopened,_=self.compare(dict(operation='queued-movement',state=closed['state'],input={'action':3}),
                                                split_multiline_messages=True)
                        self.assertEqual(reopened['randomDraws'],[])
                        # World-effect queue clocks advance on the return/re-entry turns;
                        # the cached merchant's own stock/title records remain unchanged.
                        owned={struct.unpack_from('<H',after,0x52c+shop*14)[0]}
                        stock=struct.unpack_from('<H',after,0x52e+shop*14)[0]
                        if stock:
                            owned.add(stock)
                            container=bytes.fromhex(native['state']['records'][str(stock)])
                            owned.update(struct.unpack_from('<H',container,43+i*5)[0]
                                         for i in range(struct.unpack_from('<H',container,36)[0]))
                        for retained in owned:
                            self.assertEqual(reopened['state']['records'][str(retained)],native['state']['records'][str(retained)])
                        self.assertEqual(reopened['state']['nextHandle'],native['state']['nextHandle'])

    def test_merchant_comparison_supplies_only_copied_inventory_window(self):
        function=next(node for node in ast.parse((ROOT/'analysis/check_dungeon_entry_http.py').read_text()).body
                      if isinstance(node,ast.FunctionDef) and node.name=='prepare_target_comparison_state')
        graphics=bytearray(2048)
        namespace=dict(struct=struct,graphics=graphics)
        exec(compile(ast.Module(body=[function],type_ignores=[]),'<actual-merchant-setup>','exec'),namespace)
        prepare=namespace['prepare_target_comparison_state']
        data=bytearray(65536);data[0x4d1d]=data[0x4d1c]=3;data[0x4eb6]=1
        struct.pack_into('<H',data,0x5ae,0xffff);struct.pack_into('<H',data,0x4962,0x6000)
        cell=0xce2+(3*64+4)*3;data[cell:cell+3]=bytes((1,1,1))
        for event in (16,17,18,12,6):
            state=dict(data=data.hex(),records={'24576':bytes((0,0,0,0,0,event<<2,0,0)).hex()},nextHandle=24578)
            before=dict(state)
            result=prepare('queued-movement',{'action':3},state)
            if event in (16,17,18):
                output=bytes.fromhex(result['data'])
                self.assertEqual(output[:0x4d88],data[:0x4d88]);self.assertEqual(output[0x4d8a:],data[0x4d8a:])
                self.assertEqual(output[0x4d88:0x4d8a],b'\x01\0')
                self.assertEqual(result['records'],state['records'])
            else:self.assertIs(result,state)
            self.assertEqual(state,before)
        active=bytearray(data);active[0x4eb6]=2;struct.pack_into('<H',active,0x5ae,5)
        state=dict(data=active.hex(),records={})
        self.assertEqual(bytes.fromhex(prepare('merchant-close',{},state)['data'])[0x4d88:0x4d8a],b'\x01\0')

    def test_category_eleven_type_twelve_dispatch_is_level_independent(self):
        case = json.loads((ROOT / 'analysis/recovery/episode-1-level11-type12-gas-trap-regression.json').read_text())
        state = case['state']
        data = bytes.fromhex(state['data'])
        self.assertEqual(struct.unpack_from('<H', data, 0x96)[0], 11)
        self.assertEqual((data[0x4d1d], data[0x4d1c]), (12, 10))
        target = (11, 11)
        cell = 0x0ce2 + (target[1] * 64 + target[0]) * 3
        self.assertEqual(data[cell], 34)
        trap_index = data[cell + 2]
        self.assertNotEqual(trap_index, 0)
        trap_handle = struct.unpack_from('<H', data, 0x4960 + trap_index * 2)[0]
        self.assertEqual(bytes.fromhex(state['records'][str(trap_handle)])[4] & 0x7f, 12)
        for area in (11, 16):
            area_state = dict(state)
            if area != 11:
                area_data = bytearray.fromhex(state['data'])
                struct.pack_into('<H', area_data, 0x96, area)
                area_state['data'] = area_data.hex()
            native, _ = self.compare(dict(operation='queued-movement', input={'action': case['action']}, state=area_state),
                                     logical_heap_handles=True, split_multiline_messages=True)
            self.assertEqual(len(native['randomDraws']), 39)
            self.assertEqual(native['messages'][:2], case['expected'])

    def test_reserved_clean_start_floor_turns_match_native(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-clean-start-turns-held-out-reservation.json').read_text())
        self.assertIn(reservation['status'], ('reserved-not-run', 'validated'))
        self.assertEqual(len(reservation['cases']), 12, 'The frozen reservation must remain exactly twelve cases.')
        if (reservation['status'] == 'validated' and
                reservation.get('validation', {}).get('action') == 'frozen-12-run-once'):
            self.skipTest('Frozen 12-case reservation has already run; ordinary driver gates do not replay it')
        if os.environ.get('COTW_SKIP_FROZEN_CLEAN_START') == '1':
            self.skipTest('Frozen 12-case reservation is explicitly held for its one authorized run')
        builds = {build['name']: build['attributes'] for build in reservation['builds']}
        outcomes = []
        for case in reservation['cases']:
            with self.subTest(case=case['id'], seed=case['seed']):
                result = {'id': case['id'], 'seed': case['seed'], 'floor': case['floor'],
                          'difficulty': case['difficulty'],
                          'diagnostic': 'DungeonTerrainSelfTest.Run pre-population stair BFS'}
                stage = 'native-construction'
                try:
                    prepared = step(dict(operation='construct-dungeon', input={
                        'seed': case['seed'], 'attributes': builds[case['build']],
                        'difficulty': case['difficulty'], 'floor': case['floor'], 'purchases': 4,
                        'purpose': 'held-out-validation'}))
                    self.assertEqual(prepared['provenance'], 'reserved-held-out-prepared-setup')
                    result['stairConnectivity'] = prepared['stairConnectivity']
                    result['classification'] = ('pre-population-stair-unreachable' if not prepared['stairConnectivity']['anyReachable']
                                                 else 'pre-population-stair-reachable')
                    state = prepared['state']
                    data = bytearray.fromhex(state['data'])
                    struct.pack_into('<H', data, 0x5ae, 0xffff)
                    state['data'] = data.hex()
                    self.assertEqual(data[0x96], case['floor'])
                    self.assertEqual(struct.unpack_from('<H', data, 0x4c60)[0], case['difficulty'])
                    comparisons = draws = turns = deaths = 0
                    stage = 'native-managed-movement-comparison'
                    for action in range(1, 9):
                        native, _ = self.compare(dict(operation='queued-movement', state=state,
                                                      input={'action': action}))
                        comparisons += 1
                        draws += len(native['randomDraws'])
                        after = bytes.fromhex(native['state']['data'])
                        turns += after[0x3cfa:0x3cfe] != data[0x3cfa:0x3cfe]
                        deaths += after[0x4eb6] == 4
                    result.update(outcome='prepared-native-state-parity', deathObserved=deaths > 0,
                                  deathComparisons=deaths, comparisons=comparisons,
                                  orderedRandomDraws=draws, timeAdvancingActions=turns)
                    result['classification'] = ('valid-death-compared' if deaths else
                                                'expected-unreachable-map-compared' if not prepared['stairConnectivity']['anyReachable'] else
                                                'reachable-map-compared')
                except Exception as error:
                    result.update(outcome='gameplay-mismatch' if stage == 'native-managed-movement-comparison'
                                  else 'harness-error', failedStage=stage, detail=str(error),
                                  classification='gameplay-mismatch' if stage == 'native-managed-movement-comparison'
                                  else 'harness-error')
                    outcomes.append(result)
                    continue
                outcomes.append(result)
        passed = all(item['outcome'] == 'prepared-native-state-parity' for item in outcomes)
        revision = subprocess.check_output(['git', 'rev-parse', '--short', 'HEAD'], cwd=ROOT, text=True).strip()
        cases_classified = {}
        for item in outcomes:
            cases_classified[item['classification']] = cases_classified.get(item['classification'], 0) + 1
        attempt = {
            'validatedByCommit': revision,
            'outcome': 'passed-prepared-native-state-comparison' if passed else 'partial-with-failures',
            'casesMatched': sum(item['outcome'] == 'prepared-native-state-parity' for item in outcomes),
            'casesFailed': sum(item['outcome'] != 'prepared-native-state-parity' for item in outcomes),
            'failedCaseIds': [item['id'] for item in outcomes if item['outcome'] != 'prepared-native-state-parity'],
            'casesClassified': cases_classified,
            'actionsCompared': sum(item.get('comparisons', 0) for item in outcomes),
            'orderedRngDraws': sum(item.get('orderedRandomDraws', 0) for item in outcomes),
            'evidence': 'analysis/test_turn_driver.py one-time frozen reservation run',
            'limitation': ('Prepared native dungeon states only; this does not validate clean-start campaign routing.'
                           if passed else 'Failed cases remain reserved and unretired; classify each mismatch or harness limitation before any rerun.'),
            'cases': outcomes}
        reservation.setdefault('validationAttempts', []).append(attempt)
        reservation['validation'] = {
            'validatedByCommit': revision,
            'action': 'frozen-12-run-once', 'casesPassed': len(outcomes) if passed else sum(item['outcome'] == 'prepared-native-state-parity' for item in outcomes),
            'actionsCompared': sum(item.get('comparisons', 0) for item in outcomes),
            'randomDraws': sum(item.get('orderedRandomDraws', 0) for item in outcomes), 'cases': outcomes}
        for case, result in zip(reservation['cases'], outcomes):
            if result['outcome'] == 'prepared-native-state-parity': case['status'] = 'validated'
        reservation['status'] = 'validated' if passed else 'reserved-not-run'
        (ROOT / 'analysis/recovery/episode-1-clean-start-turns-held-out-reservation.json').write_text(json.dumps(reservation, indent=2) + '\n')
        self.assertTrue(all(item['outcome'] == 'prepared-native-state-parity' for item in outcomes), outcomes)
        unreachable = sum(not item['stairConnectivity']['anyReachable'] for item in outcomes)
        print(f"Frozen held-out reservation: {len(outcomes)} native constructor states, {sum(item['comparisons'] for item in outcomes)} movement comparisons; {unreachable} cases have no pre-population walk-reachable down stair. Connectivity is diagnostic; all cases compare native and managed behavior from the prepared state.")

    def test_episode_one_player_encounters_run_through_queued_movement(self):
        paths = ('player-kill-episode-1.json.gz', 'player-floor-loot-kill-episode-1.json.gz',
                 'player-effect-cleanup-kill-episode-1.json.gz', 'player-dungeon-melee-episode-1.json.gz',
                 'player-encounter-level-up-episode-1.json.gz', 'player-level-up-kill-episode-1.json.gz',
                 'player-level20-story-episode-1.json.gz')
        directions = {(-1, -1): 8, (0, -1): 1, (1, -1): 2, (-1, 0): 7,
                      (1, 0): 3, (-1, 1): 6, (0, 1): 5, (1, 1): 4}
        cases = 0
        for filename in paths:
            traces = json.loads(gzip.decompress((ROOT / 'evidence/ghidra' / filename).read_bytes()))['traces']
            for index, trace in enumerate(traces):
                with self.subTest(fixture=filename, index=index):
                    state = dict(trace['before'], records=dict(trace['before']['records']))
                    state['nextHandle'] = max(map(int, state['records'])) + 2
                    data = bytearray.fromhex(state['data'])
                    struct.pack_into('<H', data, 0x5ae, 0xffff)
                    actor = bytes.fromhex(state['records'][str(trace['actor'])])
                    delta = (actor[23] - data[0x4d1d], actor[22] - data[0x4d1c])
                    action = directions[delta]
                    choices = [pause['choice'] for pause in trace.get('pauses', [])]
                    state['data'] = data.hex()
                    request=dict(operation='queued-movement',state=state,input={'action':action,'spellChoices':choices})
                    options=dict(allowed_data_differences=(0x4142,) if trace.get('species')==55 else ())
                    probe=self.managed_step(request)
                    if probe['unsupported']=='Native10a0:03aa synchronous scrolling paint requires declared host dirty-region provenance.':
                        # Environmental operation boundary, never a fixture index,
                        # seed or actor whitelist. Retain raw atomic refusal and
                        # compare the SAME gameplay with a separately bound host.
                        native,managed=self.compare_movement_with_declared_paint_host(request,**options)
                    else:
                        native,managed=self.compare(request,**options)
                    if filename == 'player-level20-story-episode-1.json.gz':
                        self.assertEqual([page['page'] for page in native['storyPages']], trace['pages'])
                        self.assertEqual(managed['storyPage'], trace['pages'][0] if trace['pages'] else None)
                    cases += 1
        self.assertEqual(cases, 547)

    def test_reserved_custom_handler_due_gates_match_native(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-custom-due-held-out-reservation.json').read_text())
        files = {'glob': 'entity-glob-handler-episode-1.json.gz',
                 'gruesome-troll': 'entity-gruesome-troll-episode-1.json.gz',
                 'giant-bat': 'entity-giant-bat-episode-1.json.gz',
                 'manticore': 'entity-manticore-episode-1.json.gz'}
        traces = {handler: json.loads(gzip.decompress((ROOT / 'evidence/ghidra' / filename).read_bytes()))['traces']
                  for handler, filename in files.items()}
        draws = 0
        for case in reservation['cases']:
            with self.subTest(case=case['id'], handler=case['handler'], due=case['due']):
                trace = traces[case['handler']][case['traceIndex']]
                state = dict(trace['before'])
                state['records'] = dict(trace['before']['records'])
                data = bytearray.fromhex(state['data'])
                struct.pack_into('<I', data, 0x4eb2, case['seed'])
                now = struct.unpack_from('<I', data, 0x3cfa)[0]
                state['data'] = data.hex()
                actor = bytearray.fromhex(state['records'][str(trace['actor'])])
                actor[10] |= 1
                struct.pack_into('<I', actor, 14, now if case['due'] else (now + 1) & 0xffffffff)
                state['records'][str(trace['actor'])] = actor.hex()
                input_state = dict(elapsed=1, stop=False)
                allowed = ()
                if case['handler'] == 'manticore':
                    input_state['animationClockCentiseconds'] = list(range(0, 102400, 100))
                    allowed = {0x4142}
                native, _ = self.compare(dict(state=state, input=input_state), allowed_data_differences=allowed)
                draws += len(native['randomDraws'])
        self.assertEqual(len(reservation['cases']), 8)
        print(f"PASS held-out custom due gates: 8 handler/due strata, {draws} ordered RNG draws.")

    def test_reserved_custom_ranged_visible_turns_match_native(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-custom-ranged-held-out-reservation.json').read_text())
        files = {'glob': 'entity-glob-handler-episode-1.json.gz',
                 'gruesome-troll': 'entity-gruesome-troll-episode-1.json.gz',
                 'giant-bat': 'entity-giant-bat-episode-1.json.gz',
                 'manticore': 'entity-manticore-episode-1.json.gz'}
        traces = {handler: json.loads(gzip.decompress((ROOT / 'evidence/ghidra' / filename).read_bytes()))['traces']
                  for handler, filename in files.items()}
        draws = 0
        for case in reservation['cases']:
            with self.subTest(case=case['id'], handler=case['handler'], seed=case['seed']):
                trace = traces[case['handler']][case['traceIndex']]
                state = dict(trace['before'])
                state['records'] = dict(trace['before']['records'])
                data = bytearray.fromhex(state['data'])
                struct.pack_into('<I', data, 0x4eb2, case['seed'])
                now = struct.unpack_from('<I', data, 0x3cfa)[0]
                actor = bytearray.fromhex(state['records'][str(trace['actor'])])
                actor[10] |= 1
                actor_x, actor_y = actor[23], actor[22]
                player_x, player_y = actor_x + case['relativePlayerPosition'][0], actor_y + case['relativePlayerPosition'][1]
                if not 0 <= player_x < 64 or not 0 <= player_y < 64:
                    self.fail('Reserved ranged player position leaves the native floor.')
                data[0x4d1d], data[0x4d1c] = player_x, player_y
                player_cell = 0xce3 + (player_y * 64 + player_x) * 3
                data[player_cell] |= 4
                for offset, value in ((0x3d84, 0), (0x4dde, 63), (0x4be8, 0), (0x3cf6, 63)):
                    struct.pack_into('<H', data, offset, value)
                struct.pack_into('<I', actor, 14, (now - 1) & 0xffffffff)
                state['records'][str(trace['actor'])] = actor.hex()
                state['data'] = data.hex()
                input_state = dict(elapsed=1, stop=False)
                allowed = ()
                if case['handler'] == 'manticore':
                    input_state['animationClockCentiseconds'] = list(range(0, 102400, 100))
                    allowed = {0x4142}
                native, _ = self.compare(dict(state=state, input=input_state), allowed_data_differences=allowed)
                draws += len(native['randomDraws'])
                after_actor = bytes.fromhex(native['state']['records'][str(trace['actor'])])
                self.assertGreaterEqual(struct.unpack_from('<I', after_actor, 14)[0], now)
        self.assertEqual(len(reservation['cases']), 4)
        print(f'PASS held-out ranged custom handlers: 4 due/awake/visible states, {draws} ordered RNG draws.')

    def test_reserved_custom_turn_conditions_match_native(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-custom-turn-condition-held-out-reservation.json').read_text())
        files = {'glob': 'entity-glob-handler-episode-1.json.gz',
                 'gruesome-troll': 'entity-gruesome-troll-episode-1.json.gz',
                 'giant-bat': 'entity-giant-bat-episode-1.json.gz',
                 'manticore': 'entity-manticore-episode-1.json.gz'}
        traces = {handler: json.loads(gzip.decompress((ROOT / 'evidence/ghidra' / filename).read_bytes()))['traces']
                  for handler, filename in files.items()}
        draws = 0
        for case in reservation['cases']:
            with self.subTest(case=case['id']):
                trace = traces[case['handler']][case['traceIndex']]
                state = dict(trace['before'])
                state['records'] = dict(trace['before']['records'])
                data = bytearray.fromhex(state['data'])
                struct.pack_into('<I', data, 0x4eb2, case['seed'])
                actor = bytearray.fromhex(state['records'][str(trace['actor'])])
                actor_x, actor_y = actor[23], actor[22]
                player_x, player_y = actor_x + case['playerOffset'][0], actor_y
                self.assertLess(player_x, 64)
                data[0x4d1d], data[0x4d1c] = player_x, player_y
                for x in range(actor_x + 1, player_x):
                    data[0xce2 + (player_y * 64 + x) * 3] = 0 if case['blockedSight'] else 1
                data[0xce2 + (player_y * 64 + player_x) * 3 + 1] |= 4
                actor[10] = actor[10] | 1 if case['awake'] else actor[10] & 0xfe
                struct.pack_into('<I', actor, 14, struct.unpack_from('<I', data, 0x3cfa)[0])
                state['records'][str(trace['actor'])] = actor.hex()
                state['data'] = data.hex()
                input_state = dict(elapsed=1, stop=False)
                allowed = ()
                if case['handler'] == 'manticore':
                    input_state['animationClockCentiseconds'] = list(range(0, 102400, 100))
                    allowed = {0x4142}
                native, _ = self.compare(dict(state=state, input=input_state), allowed_data_differences=allowed)
                draws += len(native['randomDraws'])
        self.assertEqual(len(reservation['cases']), 16)
        self.assertGreater(draws, 0)
        print(f"PASS held-out custom wake/range/sight conditions: 16 cases across four handlers, {draws} ordered RNG draws.")

    def test_reserved_manticore_viewport_bypass_matches_native(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-manticore-viewport-bypass-held-out-reservation.json').read_text())
        traces = json.loads(gzip.decompress((ROOT / 'evidence/ghidra/entity-manticore-episode-1.json.gz').read_bytes()))['traces']
        draws = attacks = 0
        for case in reservation['cases']:
            with self.subTest(case=case['id'], seed=case['seed']):
                trace = traces[case['traceIndex']]
                state = dict(trace['before'])
                state['records'] = dict(trace['before']['records'])
                data = bytearray.fromhex(state['data'])
                struct.pack_into('<I', data, 0x4eb2, case['seed'])
                now = struct.unpack_from('<I', data, 0x3cfa)[0]
                actor = bytearray.fromhex(state['records'][str(trace['actor'])])
                actor[10] |= 0x81
                player_x, player_y = actor[23] + case['playerOffset'][0], actor[22] + case['playerOffset'][1]
                self.assertLess(player_x, 64)
                data[0x4d1d], data[0x4d1c] = player_x, player_y
                data[0xce3 + (player_y * 64 + player_x) * 3] |= 4
                for offset, value in ((0x3d84, 0), (0x4dde, 0), (0x4be8, 0), (0x3cf6, 0)):
                    struct.pack_into('<H', data, offset, value)
                struct.pack_into('<I', actor, 14, (now - 1) & 0xffffffff)
                state['records'][str(trace['actor'])] = actor.hex()
                state['data'] = data.hex()
                request = dict(state=state, input=dict(elapsed=1, stop=False,
                    animationClockCentiseconds=list(range(0, 102400, 100))))
                native, _ = self.compare(request, allowed_data_differences={0x4142})
                draws += len(native['randomDraws'])
                after_actor = bytes.fromhex(native['state']['records'][str(trace['actor'])])
                self.assertLessEqual(struct.unpack_from('<H', after_actor, 30)[0], struct.unpack_from('<H', actor, 30)[0])
                attacks += struct.unpack_from('<H', after_actor, 30)[0] < struct.unpack_from('<H', actor, 30)[0]
        self.assertGreater(attacks, 0, 'Reserved RNG seeds did not reach the off-viewport spike attack.')
        print(f'PASS held-out Manticore viewport bypass: {len(reservation["cases"])} cases, {attacks} attacks, {draws} ordered RNG draws.')

    def test_reserved_world_effect_7c_summons_thief_general_path_matches_native(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-world-effect-7c-held-out-reservation.json').read_text())
        traces = json.loads(gzip.decompress((ROOT / 'evidence/ghidra/fountain-drink-episode-1.json.gz').read_bytes()))['traces']
        draws = spawns = 0
        for case in reservation['cases']:
            with self.subTest(case=case['id']):
                trace = traces[case['traceIndex']]
                state = dict(trace['before'])
                state['records'] = dict(trace['before']['records'])
                data = bytearray.fromhex(state['data'])
                struct.pack_into('<I', data, 0x4eb2, case['seed'])
                struct.pack_into('<HHHHH', data, 0x4de0, 1, 0x7c, 0, 0, 0)
                state['data'] = data.hex()
                request = dict(state=state, input=dict(elapsed=case['elapsed'], stop=False))
                native, _ = self.compare(request)
                draws += len(native['randomDraws'])
                after_data = bytes.fromhex(native['state']['data'])
                actors = struct.unpack_from('<H', after_data, 0x4eba)[0]
                before_actors = struct.unpack_from('<H', data, 0x4eba)[0]
                before_count = struct.unpack_from('<H', bytes.fromhex(state['records'][str(before_actors)]), 0)[0] if before_actors else 0
                after_count = struct.unpack_from('<H', bytes.fromhex(native['state']['records'][str(actors)]), 0)[0] if actors else 0
                spawned = after_count == before_count + 1
                self.assertEqual(spawned, case['expectedSpawn'])
                spawns += spawned
        self.assertEqual(spawns, 2)
        print(f'PASS held-out world-effect 0x7c: {len(reservation["cases"])} placement outcomes, {spawns} Thieves, {draws} ordered RNG draws.')

    def test_reserved_world_effect_7c_selects_depth_weighted_creatures(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-world-effect-7c-random-held-out-reservation.json').read_text())
        traces = json.loads(gzip.decompress((ROOT / 'evidence/ghidra/fountain-drink-episode-1.json.gz').read_bytes()))['traces']
        draws = spawns = 0
        for case in reservation['cases']:
            with self.subTest(case=case['id']):
                source = traces[case['traceIndex']]
                state = dict(source['before']); state['records'] = dict(source['before']['records'])
                data = bytearray.fromhex(state['data'])
                struct.pack_into('<I', data, 0x4eb2, case['seed'])
                struct.pack_into('<5H', data, 0x4de0, 1, 0x7c, 0xffff, 0, 0)
                state['data'] = data.hex()
                native, _ = self.compare(dict(state=state, input=dict(elapsed=case['elapsed'], stop=False)))
                draws += len(native['randomDraws'])
                self.assertEqual(len(native['randomDraws']), case['expectedRandomDrawCount'])
                before_handles = set(state['records'])
                created = [(int(handle), bytes.fromhex(raw)) for handle, raw in native['state']['records'].items()
                           if handle not in before_handles]
                species = [record[1] for handle, record in created
                           if len(record) >= 34 and struct.unpack_from('<H', record, 28)[0] == handle]
                self.assertEqual(bool(species), case['expectedSpawn'])
                if case['expectedSpecies'] is not None:
                    self.assertIn(case['expectedSpecies'], species)
                spawns += bool(species)
        self.assertEqual((spawns, draws), (6, 27))
        print(f'PASS held-out world-effect 0x7c weighted selection: {len(reservation["cases"])} cases, {spawns} creatures, {draws} ordered RNG draws.')

    def test_reserved_world_effect_0d_expiry_loads_attack_descriptor(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-world-effect-0d-held-out-reservation.json').read_text())
        self.assertEqual(reservation['status'], 'validated')
        draws = 0
        for case in reservation['cases']:
            with self.subTest(case=case['id']):
                source = self.traces[case['traceIndex']]['before']
                state = dict(source)
                state['records'] = dict(source['records'])
                data = bytearray.fromhex(state['data'])
                struct.pack_into('<I', data, 0x4eb2, case['seed'])
                struct.pack_into('<5H', data, 0x4de0, 1, 0x0d, case['parameter'], case['arg0'], case['arg1'])
                state['data'] = data.hex()
                native, _ = self.compare(dict(state=state, input=dict(elapsed=600, stop=False)))
                draws += len(native['randomDraws'])
                after = bytes.fromhex(native['state']['data'])
                self.assertEqual(struct.unpack_from('<HHH', after, 0x90),
                                 (case['arg1'], case['arg0'], case['parameter']))
        self.assertEqual(draws, reservation['validation']['orderedRandomDraws'])
        print(f"PASS held-out world-effect 0x0d: {len(reservation['cases'])} descriptor cases, {draws} ordered RNG draws.")

    def test_reserved_world_effect_0e_expiry_adds_combat_bonus(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-world-effect-0e-held-out-reservation.json').read_text())
        self.assertEqual(reservation['status'], 'validated')
        draws = 0
        for case in reservation['cases']:
            with self.subTest(case=case['id']):
                source = self.traces[case['traceIndex']]['before']
                state = dict(source)
                state['records'] = dict(source['records'])
                data = bytearray.fromhex(state['data'])
                struct.pack_into('<I', data, 0x4eb2, case['seed'])
                before_count = struct.unpack_from('<H', data, 0x4d26)[0]
                struct.pack_into('<5H', data, 0x4de0, 1, 0x0e, case['parameter'], case['arg0'], case['arg1'])
                state['data'] = data.hex()
                native, _ = self.compare(dict(state=state, input=dict(elapsed=600, stop=False)))
                draws += len(native['randomDraws'])
                after = bytes.fromhex(native['state']['data'])
                self.assertEqual(struct.unpack_from('<H', after, 0x4d26)[0], before_count + 1)
                self.assertEqual(struct.unpack_from('<HHH', after, 0x4d70 + before_count * 6),
                                 (case['parameter'], case['arg0'], case['arg1']))
        self.assertEqual(draws, reservation['validation']['orderedRandomDraws'])
        print(f"PASS held-out world-effect 0x0e: {len(reservation['cases'])} combat-bonus cases, {draws} ordered RNG draws.")

    def test_reserved_world_effect_19_expiry_adds_fixed_combat_rows(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-world-effect-19-held-out-reservation.json').read_text())
        self.assertEqual(reservation['status'], 'validated')
        draws = 0
        expected = ((0x0100, 0x0202, 0), (2, 0x0303, 0), (0x0020, 0x0404, 0))
        for case in reservation['cases']:
            with self.subTest(case=case['id']):
                source = self.traces[case['traceIndex']]['before']
                state = dict(source)
                state['records'] = dict(source['records'])
                data = bytearray.fromhex(state['data'])
                struct.pack_into('<I', data, 0x4eb2, case['seed'])
                before_count = struct.unpack_from('<H', data, 0x4d26)[0]
                struct.pack_into('<5H', data, 0x4de0, 1, 0x19, 0, 0, 0)
                state['data'] = data.hex()
                native, _ = self.compare(dict(state=state, input=dict(elapsed=600, stop=False)))
                draws += len(native['randomDraws'])
                after = bytes.fromhex(native['state']['data'])
                self.assertEqual(struct.unpack_from('<H', after, 0x4d26)[0], before_count + len(expected))
                rows = tuple(struct.unpack_from('<HHH', after, 0x4d70 + (before_count + index) * 6)
                             for index in range(len(expected)))
                self.assertEqual(rows, expected)
        self.assertEqual(draws, reservation['validation']['orderedRandomDraws'])
        print(f"PASS held-out world-effect 0x19: {len(reservation['cases'])} fixed-row cases, {draws} ordered RNG draws.")

    def test_reserved_world_effect_1a_expiry_adds_fixed_combat_row(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-world-effect-1a-held-out-reservation.json').read_text())
        self.assertEqual(reservation['status'], 'validated')
        draws = 0
        for case in reservation['cases']:
            with self.subTest(case=case['id']):
                source = self.traces[case['traceIndex']]['before']
                state = dict(source)
                state['records'] = dict(source['records'])
                data = bytearray.fromhex(state['data'])
                struct.pack_into('<I', data, 0x4eb2, case['seed'])
                before_count = struct.unpack_from('<H', data, 0x4d26)[0]
                struct.pack_into('<5H', data, 0x4de0, 1, 0x1a, 0, 0, 0)
                state['data'] = data.hex()
                native, _ = self.compare(dict(state=state, input=dict(elapsed=600, stop=False)))
                draws += len(native['randomDraws'])
                after = bytes.fromhex(native['state']['data'])
                self.assertEqual(struct.unpack_from('<H', after, 0x4d26)[0], before_count + 1)
                self.assertEqual(struct.unpack_from('<HHH', after, 0x4d70 + before_count * 6), (4, 0x0303, 0))
        self.assertEqual(draws, reservation['validation']['orderedRandomDraws'])
        print(f"PASS held-out world-effect 0x1a: {len(reservation['cases'])} fixed-row cases, {draws} ordered RNG draws.")

    def test_reserved_world_effect_7c_explicit_species_uses_default_for_large_groups(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-world-effect-7c-explicit-species-held-out-reservation.json').read_text())
        traces = json.loads(gzip.decompress((ROOT / 'evidence/ghidra/fountain-drink-episode-1.json.gz').read_bytes()))['traces']
        for case in reservation['cases']:
            with self.subTest(case=case['id']):
                state = dict(traces[case['traceIndex']]['before'])
                state['records'] = dict(state['records'])
                data = bytearray.fromhex(state['data'])
                struct.pack_into('<I', data, 0x4eb2, case['seed'])
                struct.pack_into('<5H', data, 0x4de0, 1, 0x7c, case['group'], case['species'], 0)
                state['data'] = data.hex()
                self.compare(dict(state=state, input=dict(elapsed=case['elapsed'], stop=False)))

    def test_reserved_world_effect_7d_group9_summons_match_native(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-world-effect-7d-held-out-reservation.json').read_text())
        traces = json.loads(gzip.decompress((ROOT / 'evidence/ghidra/fountain-drink-episode-1.json.gz').read_bytes()))['traces']
        draws = spawns = 0
        for case in reservation['cases']:
            with self.subTest(case=case['id']):
                trace = traces[case['traceIndex']]
                state = dict(trace['before'])
                state['records'] = dict(trace['before']['records'])
                data = bytearray.fromhex(state['data'])
                struct.pack_into('<I', data, 0x4eb2, case['seed'])
                struct.pack_into('<HHHHH', data, 0x4de0, 1, 0x7d, 0, 0, 0)
                state['data'] = data.hex()
                native, _ = self.compare(dict(state=state, input=dict(elapsed=case['elapsed'], stop=False)))
                draws += len(native['randomDraws'])
                after = bytes.fromhex(native['state']['data'])
                registry = struct.unpack_from('<H', after, 0x4eba)[0]
                before_registry = struct.unpack_from('<H', data, 0x4eba)[0]
                before_count = struct.unpack_from('<H', bytes.fromhex(state['records'][str(before_registry)]), 0)[0] if before_registry else 0
                after_count = struct.unpack_from('<H', bytes.fromhex(native['state']['records'][str(registry)]), 0)[0] if registry else 0
                spawned = after_count == before_count + 1
                self.assertEqual(spawned, case['expectedSpawn'])
                if 'expectedSpecies' in case:
                    self.assertTrue(spawned)
                    group_draws = [draw['value'] for draw in native['randomDraws'] if draw['bound'] == 9]
                    if 'expectedRejectedSpecies' in case:
                        self.assertEqual(group_draws[0], case['expectedRejectedSpecies'] - 42)
                        self.assertEqual(group_draws[1], case['expectedSpecies'] - 42)
                    else:
                        self.assertEqual(group_draws[0], case['expectedSpecies'] - 42)
                    actor = struct.unpack_from('<H', bytes.fromhex(native['state']['records'][str(registry)]), 4 + (after_count - 1) * 2)[0]
                    self.assertEqual(bytes.fromhex(native['state']['records'][str(actor)])[1], case['expectedSpecies'])
                spawns += spawned
        self.assertEqual(spawns, 7)
        print(f'PASS held-out world-effect 0x7d group9 summon: {len(reservation["cases"])} placement outcomes, {spawns} creatures, {draws} ordered RNG draws.')

    def test_reserved_scheduler_calendar_rollover_matches_native(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-calendar-rollover-held-out-reservation.json').read_text())
        builds = {build['name']: build['attributes'] for build in reservation['builds']}
        draws = 0
        for case in reservation['cases']:
            with self.subTest(case=case['id'], floor=case['floor'], difficulty=case['difficulty']):
                setup = step(dict(operation='construct-dungeon', input=dict(seed=case['seed'], floor=case['floor'],
                    difficulty=case['difficulty'], attributes=builds[case['build']], purchases=0,
                    purpose='held-out-validation')))
                self.assertEqual(setup['provenance'], 'reserved-held-out-prepared-setup')
                state = setup['state']
                state['records'] = dict(state['records'])
                data = bytearray.fromhex(state['data'])
                registry = struct.unpack_from('<H', data, 0x4eba)[0]
                clock = struct.unpack_from('<I', data, 0x3cfa)[0]
                target = (clock + 65535) & 0xffffffff
                if registry:
                    actors = bytes.fromhex(state['records'][str(registry)])
                    count = struct.unpack_from('<H', actors, 0)[0]
                    for index in range(count):
                        actor = struct.unpack_from('<H', actors, 4 + index * 2)[0]
                        raw = bytearray.fromhex(state['records'][str(actor)])
                        struct.pack_into('<I', raw, 14, (target + 100) & 0xffffffff)
                        state['records'][str(actor)] = raw.hex()
                data[0x4c52:0x4c59] = bytes((255, 23, 5, 9, 11, 4, 9))
                state['data'] = data.hex()
                native, _ = self.compare(dict(state=state, input=dict(elapsed=10000, stop=False)))
                after = bytes.fromhex(native['state']['data'])
                self.assertEqual(tuple(after[0x4c52:0x4c59]), (0, 0, 1, 6, 7, 4, 9))
                draws += len(native['randomDraws'])
        self.assertEqual(len(reservation['cases']), 8)
        print(f"PASS held-out scheduler calendar rollover: 8 floor/difficulty/build strata, {draws} ordered RNG draws.")

    def test_reserved_calendar_rollover_with_due_creature_matches_native(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-calendar-rollover-due-actor-reservation.json').read_text())
        builds = {build['name']: build['attributes'] for build in reservation['builds']}
        draws = 0
        for case in reservation['cases']:
            with self.subTest(case=case['id'], floor=case['floor'], difficulty=case['difficulty']):
                setup = step(dict(operation='construct-dungeon', input=dict(seed=case['seed'], floor=case['floor'],
                    difficulty=case['difficulty'], attributes=builds[case['build']], purchases=0,
                    purpose='held-out-validation')))
                self.assertEqual(setup['provenance'], 'reserved-held-out-prepared-setup')
                state = setup['state']
                state['records'] = dict(state['records'])
                data = bytearray.fromhex(state['data'])
                registry = struct.unpack_from('<H', data, 0x4eba)[0]
                self.assertNotEqual(registry, 0)
                actor_list = bytes.fromhex(state['records'][str(registry)])
                count = struct.unpack_from('<H', actor_list, 0)[0]
                self.assertGreater(count, 0)
                clock = struct.unpack_from('<I', data, 0x3cfa)[0]
                target = (clock + 10000) & 0xffffffff
                due_actor = struct.unpack_from('<H', actor_list, 4)[0]
                for index in range(count):
                    actor = struct.unpack_from('<H', actor_list, 4 + index * 2)[0]
                    raw = bytearray.fromhex(state['records'][str(actor)])
                    deadline = (target - 1) & 0xffffffff if actor == due_actor else (target + 100) & 0xffffffff
                    struct.pack_into('<I', raw, 14, deadline)
                    state['records'][str(actor)] = raw.hex()
                data[0x4c52:0x4c59] = bytes((255, 23, 5, 9, 11, 4, 9))
                state['data'] = data.hex()
                native, _ = self.compare(dict(state=state, input=dict(elapsed=10000, stop=False)))
                after = bytes.fromhex(native['state']['data'])
                self.assertEqual(tuple(after[0x4c52:0x4c59]), (0, 0, 1, 6, 7, 4, 9))
                actor_after = bytes.fromhex(native['state']['records'][str(due_actor)])
                self.assertGreaterEqual(struct.unpack_from('<I', actor_after, 14)[0], target)
                draws += len(native['randomDraws'])
        self.assertEqual(len(reservation['cases']), 8)
        print(f"PASS held-out calendar rollover with due creature: 8 floor/difficulty/build strata, {draws} ordered RNG draws.")

    def test_reserved_multiple_due_creatures_match_native_ordering(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-multiple-due-creatures-held-out-reservation.json').read_text())
        self.assertIn(reservation['status'], ('reserved-not-run', 'validated'))
        draws = 0
        for case in reservation['cases']:
            with self.subTest(case=case['id']):
                setup = step(dict(operation='construct-dungeon', input=dict(seed=case['seed'], floor=case['floor'],
                    difficulty=case['difficulty'], attributes=case['attributes'], purchases=0,
                    purpose='held-out-validation')))
                self.assertEqual(setup['provenance'], 'reserved-held-out-prepared-setup')
                state = setup['state']; state['records'] = dict(state['records'])
                data = bytearray.fromhex(state['data'])
                registry = struct.unpack_from('<H', data, 0x4eba)[0]
                self.assertNotEqual(registry, 0)
                actor_list = bytes.fromhex(state['records'][str(registry)])
                count = struct.unpack_from('<H', actor_list)[0]
                self.assertGreaterEqual(count, 2)
                first, second = struct.unpack_from('<HH', actor_list, 4)
                self.assertNotEqual(first, second)
                target = (struct.unpack_from('<I', data, 0x3cfa)[0] + 50) & 0xffffffff
                deadlines = {'same': (target - 1, target - 1),
                             'first-then-second': (target - 1, target - 50),
                             'second-then-first': (target - 50, target - 1)}[case['actorDeadlines']]
                for index in range(count):
                    actor = struct.unpack_from('<H', actor_list, 4 + index * 2)[0]
                    raw = bytearray.fromhex(state['records'][str(actor)])
                    raw[10] |= 1
                    deadline = deadlines[0] if actor == first else deadlines[1] if actor == second else (target + 100) & 0xffffffff
                    struct.pack_into('<I', raw, 14, deadline & 0xffffffff)
                    state['records'][str(actor)] = raw.hex()
                state['data'] = data.hex()
                native, _ = self.compare(dict(state=state, input=dict(elapsed=50, stop=True)))
                draws += len(native['randomDraws'])
                final = native['state']
                for actor in (first, second):
                    actor_after = bytes.fromhex(final['records'][str(actor)])
                    self.assertGreaterEqual(struct.unpack_from('<I', actor_after, 14)[0], target)
        self.assertEqual(len(reservation['cases']), 4)
        self.assertGreater(draws, 0)
        print(f"PASS held-out multiple due creatures: 4 two-actor orderings across floors3/4 and difficulties0-3, {draws} ordered RNG draws.")

    def test_reserved_mixed_calendar_effects_and_due_creature_match_native(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-mixed-calendar-effects-held-out-reservation.json').read_text())
        builds = {build['name']: build['attributes'] for build in reservation['builds']}
        draws = 0
        for case in reservation['cases']:
            with self.subTest(case=case['id']):
                setup = step(dict(operation='construct-dungeon', input=dict(seed=case['seed'], floor=case['floor'],
                    difficulty=case['difficulty'], attributes=builds[case['build']], purchases=0,
                    purpose='held-out-validation')))
                self.assertEqual(setup['provenance'], 'reserved-held-out-prepared-setup')
                state = setup['state']; state['records'] = dict(state['records'])
                data = bytearray.fromhex(state['data'])
                registry = struct.unpack_from('<H', data, 0x4eba)[0]
                actor_list = bytes.fromhex(state['records'][str(registry)])
                count = struct.unpack_from('<H', actor_list, 0)[0]
                self.assertGreater(count, 0)
                clock = struct.unpack_from('<I', data, 0x3cfa)[0]
                target = (clock + 10000) & 0xffffffff
                due_actor = struct.unpack_from('<H', actor_list, 4)[0]
                for i in range(count):
                    actor = struct.unpack_from('<H', actor_list, 4 + i * 2)[0]
                    raw = bytearray.fromhex(state['records'][str(actor)])
                    struct.pack_into('<I', raw, 14, (target - 1) & 0xffffffff if actor == due_actor else (target + 100) & 0xffffffff)
                    state['records'][str(actor)] = raw.hex()
                data[0x4c52:0x4c59] = bytes((255, 23, 5, 9, 11, 4, 9))
                struct.pack_into('<5H', data, 0x4e1e, 1, 3, 0xfffa, 0, 0)
                struct.pack_into('<5H', data, 0x4de0, 1, 0x40, 0xffff, 0x1234, 0xabcd)
                fast, slow = state['nextHandle'], state['nextHandle'] + 2
                state['nextHandle'] += 4
                struct.pack_into('<HH', data, 0x504, slow, fast)
                state['records'][str(fast)] = struct.pack('<HH5H', 1, 1, 1, 0x20, 2, 0, 0).hex()
                state['records'][str(slow)] = struct.pack('<HH5H', 1, 1, 1, 0x20, 3, 0, 0).hex()
                state['data'] = data.hex()
                native, _ = self.compare(dict(state=state, input=dict(elapsed=10000, stop=False)))
                after = bytes.fromhex(native['state']['data'])
                self.assertEqual(tuple(after[0x4c52:0x4c59]), (0, 0, 1, 6, 7, 4, 9))
                self.assertEqual(struct.unpack_from('<H', after, 0x504)[0], 0)
                self.assertEqual(struct.unpack_from('<H', after, 0x506)[0], 0)
                self.assertEqual(struct.unpack_from('<H', after, 0x4de0)[0], 0)
                self.assertEqual(struct.unpack_from('<H', after, 0x4e1e)[0], 0)
                self.assertIn('You feel faster', '\n'.join(native['messages']))
                draws += len(native['randomDraws'])
        self.assertEqual(len(reservation['cases']), 8)
        print(f"PASS held-out mixed calendar and effects: 8 floor/difficulty strata, {draws} ordered RNG draws.")

    def test_reserved_mixed_expiry_callbacks_and_queue_promotion_match_native(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-mixed-expiry-callbacks-held-out-reservation.json').read_text())
        builds = {build['name']: build['attributes'] for build in json.loads(
            (ROOT / 'analysis/recovery/episode-1-mixed-calendar-effects-held-out-reservation.json').read_text())['builds']}
        draws = 0
        for case in reservation['cases']:
            setup = step(dict(operation='construct-dungeon', input=dict(seed=case['seed'], floor=case['floor'],
                difficulty=case['difficulty'], attributes=builds[case['build']], purchases=0,
                purpose='held-out-validation')))
            self.assertEqual(setup['provenance'], 'reserved-held-out-prepared-setup')
            for variant in reservation['variants']:
                with self.subTest(case=case['id'], world=variant['worldCurrent'][1]):
                    state = json.loads(json.dumps(setup['state']))
                    data = bytearray.fromhex(state['data'])
                    queue_revision = struct.unpack_from('<H', data, 0x508)[0]
                    registry = struct.unpack_from('<H', data, 0x4eba)[0]
                    actors = bytes.fromhex(state['records'][str(registry)])
                    target = (struct.unpack_from('<I', data, 0x3cfa)[0] + 10000) & 0xffffffff
                    for index in range(struct.unpack_from('<H', actors)[0]):
                        actor = struct.unpack_from('<H', actors, 4 + index * 2)[0]
                        raw = bytearray.fromhex(state['records'][str(actor)])
                        struct.pack_into('<I', raw, 14, (target + 100) & 0xffffffff)
                        state['records'][str(actor)] = raw.hex()
                    data[0x4c52:0x4c59] = bytes((255, 23, 5, 9, 11, 4, 9))
                    struct.pack_into('<5H', data, 0x4e1e, *variant['playerCurrent'])
                    struct.pack_into('<5H', data, 0x4de0, *variant['worldCurrent'])
                    next_handle = state['nextHandle']
                    slow, fast = next_handle, next_handle + 2
                    state['nextHandle'] += 4
                    struct.pack_into('<HH', data, 0x504, slow, fast)
                    state['records'][str(slow)] = struct.pack('<HH5H', 1, 1, *variant['slowDamage']).hex()
                    state['records'][str(fast)] = struct.pack('<HH5H', 1, 1, *variant['fastDamage']).hex()
                    for offset, key in ((0x4ce6, 'playerPending'), (0x4154, 'worldPending')):
                        handle = state['nextHandle']; state['nextHandle'] += 2
                        struct.pack_into('<H', data, offset, handle)
                        state['records'][str(handle)] = struct.pack('<HH5H', 1, 1, *variant[key]).hex()
                    state['data'] = data.hex()
                    request = dict(state=state, input=dict(elapsed=10000, stop=False,
                        animationClockCentiseconds=list(range(0, 102400, 100))))
                    native, _ = self.compare(request)
                    after = bytes.fromhex(native['state']['data'])
                    self.assertEqual([struct.unpack_from('<H', after, pointer)[0]
                                      for pointer in (0x4ce6, 0x4154, 0x504, 0x506)], [0, 0, 0, 0])
                    self.assertEqual(struct.unpack_from('<H', after, 0x508)[0], queue_revision)
                    draws += len(native['randomDraws'])
        self.assertEqual(len(reservation['cases']) * len(reservation['variants']), 48)
        print(f"PASS held-out mixed expiry callbacks and queue promotion: 48 comparisons, {draws} ordered RNG draws.")

    def test_reserved_scheduler_clock_rebase_matches_native(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-clock-rebase-held-out-reservation.json').read_text())
        builds = {build['name']: build['attributes'] for build in reservation['builds']}
        draws = 0
        for case in reservation['cases']:
            with self.subTest(case=case['id'], floor=case['floor'], difficulty=case['difficulty']):
                setup = step(dict(operation='construct-dungeon', input=dict(seed=case['seed'], floor=case['floor'],
                    difficulty=case['difficulty'], attributes=builds[case['build']], purchases=0,
                    purpose='held-out-validation')))
                self.assertEqual(setup['provenance'], 'reserved-held-out-prepared-setup')
                state = setup['state']
                state['records'] = dict(state['records'])
                data = bytearray.fromhex(state['data'])
                registry = struct.unpack_from('<H', data, 0x4eba)[0]
                if registry:
                    actors = state['records'][str(registry)]
                    count = struct.unpack_from('<H', bytes.fromhex(actors), 0)[0]
                    for index in range(count):
                        actor = struct.unpack_from('<H', bytes.fromhex(actors), 4 + index * 2)[0]
                        raw = bytearray.fromhex(state['records'][str(actor)])
                        struct.pack_into('<I', raw, 14, 0xfffffff0)
                        state['records'][str(actor)] = raw.hex()
                struct.pack_into('<I', data, 0x3cfa, 0xffffeff0)
                state['data'] = data.hex()
                native, _ = self.compare(dict(state=state, input=dict(elapsed=50, stop=False)))
                draws += len(native['randomDraws'])
        self.assertEqual(len(reservation['cases']), 12)
        print(f"PASS held-out scheduler clock rebase: 12 floor/difficulty/build strata, {draws} ordered RNG draws.")

    def test_rng_draw_sequence_including_zero_bound_and_unsigned_limits(self):
        for seed in (0, 1, 12345678, 0x7fffffff, 0xffffffff):
            for bound in (0, 1, 100, 65535):
                with self.subTest(seed=seed, bound=bound):
                    data = bytearray(65536)
                    struct.pack_into('<I', data, 0x4eb2, seed)
                    request = dict(operation='random', state=dict(data=data.hex(), records={}, nextHandle=0x6000),
                                   input=dict(bound=bound))
                    result, _ = self.compare(request)
                    self.assertEqual(len(result['randomDraws']), 1)

    def test_omitted_operation_matches_explicit_turn_through_native_api_hooks(self):
        trace=self.traces[0]
        request=dict(state=trace['before'],input=dict(elapsed=trace['elapsed'],stop=trace['stop']))
        default_native,default_managed=self.compare(request)
        explicit_native,explicit_managed=self.compare(dict(request,operation='turn'))
        self.assertEqual(default_native,explicit_native)
        self.assertEqual(default_managed,explicit_managed)

    def test_existing_default_creature_turns_compare_messages_heap_and_every_rng_draw(self):
        for index, trace in enumerate(self.traces):
            with self.subTest(index=index, species=trace['species']):
                self.compare(dict(state=trace['before'], input=dict(elapsed=trace['elapsed'], stop=trace['stop'])))

    def disarm_state(self, terrain=0x22, dexterity=72, level=1, seed=1, kind=1, dungeon=False):
        if dungeon:
            source=step(dict(operation="construct-fixed-state",input=dict(attributes=[45]*4,difficulty=0,seed=0x12345678,area=8,entry=0,localDateTime="1993-08-07T14:22:09+00:00")))["state"]
            state=dict(source,records=dict(source["records"]))
            data=bytes.fromhex(state["data"]);clock=struct.unpack_from("<I",data,0x3cfa)[0]
            registry_handle=struct.unpack_from("<H",data,0x4eba)[0]
            registry=bytes.fromhex(state["records"][str(registry_handle)]) if registry_handle else bytes(4)
            for i in range(struct.unpack_from("<H",registry)[0]):
                handle=struct.unpack_from("<H",registry,4+i*2)[0];raw=bytearray.fromhex(state["records"][str(handle)])
                struct.pack_into("<I",raw,14,clock+100000);state["records"][str(handle)]=raw.hex()
        else:state,_=self.inventory_transfer_state()
        state=dict(state,records=dict(state['records']))
        data=bytearray.fromhex(state['data'])
        # Native dungeon fixture ends at construction; declare the ordinary gameplay host context.
        struct.pack_into("<H",data,0x5ae,65535);data[0x4eb6]=1
        x,y=data[0x4d1d]+1,data[0x4d1c]
        cell=0xce2+(y*64+x)*3
        index=next(index for index in range(1,256) if struct.unpack_from('<H',data,0x4960+index*2)[0]==0)
        handle=state['nextHandle'];state['nextHandle']+=2
        state['records'][str(handle)]=bytes((0,0,0,0,kind,0,0,0)).hex()
        struct.pack_into('<H',data,0x4960+index*2,handle)
        data[cell:cell+3]=bytes((terrain,1,index))
        data[0x4cef]=dexterity&255;struct.pack_into('<H',data,0x4d04,level)
        struct.pack_into('<I',data,0x4eb2,seed)
        state['data']=data.hex()
        return state,[x,y],cell,index

    def test_disarm_whole_target_lifecycle_and_valid_outcomes(self):
        for terrain in (0x22,0x3d,0xa1):
            state,target,cell,index=self.disarm_state(terrain=terrain)
            for stage in ('begin','cancel','resolve'):
                with self.subTest(terrain=terrain,stage=stage):
                    native,managed=self.compare(dict(operation='player-disarm',state=state,input=dict(stage=stage,target=target)))
                    after=bytes.fromhex(native['state']['data'])
                    if stage!='resolve':self.assertEqual(native['randomDraws'],[])
                    if stage=='resolve':self.assertEqual(after[cell],{0x22:1,0x3d:2,0xa1:3}[terrain])
        state,target,cell,index=self.disarm_state()
        data=bytes.fromhex(state['data']);player=[data[0x4d1d],data[0x4d1c]]
        for point in (player,[player[0]+2,player[1]],[player[0],player[1]+1]):
            with self.subTest(refused_target=point):
                native,managed=self.compare(dict(operation='player-disarm',state=state,input=dict(target=point)))
                self.assertEqual(native['randomDraws'],[])
                self.assertEqual(bytes.fromhex(native['state']['data'])[0x3cfa:0x3cfe],data[0x3cfa:0x3cfe])

    def test_disarm_unsigned_threshold_failure_trigger_and_experience_continuations(self):
        # Predetermined branch inputs, not held-out reservations or admission seeds.
        # Draws derive from the original LCG; no state is selected from campaign outcomes.
        seeds={draw:next(seed for seed in range(65536) if ((((seed*69069+1)&0xffffffff)>>16)*100)>>16==draw) for draw in (0,1,30,31,94,95,99)}
        cases=[(-3,1,0),(-3,1,1),(0,1,30),(0,1,31),(0,1,94),(0,1,95),(0,1,99),(127,65535,0)]
        for dexterity,level,draw in cases:
            with self.subTest(dexterity=dexterity,level=level,draw=draw):
                state,target,cell,index=self.disarm_state(dexterity=dexterity,level=level,seed=seeds[draw],dungeon=draw>=95)
                native,managed=self.compare(dict(operation='player-disarm',state=state,input=dict(target=target)))
                self.assertEqual(native['randomDraws'][0]['value'],draw)
                after=bytes.fromhex(native['state']['data'])
                threshold=(int(dexterity/2)+30+level)&65535
                if threshold>draw:self.assertEqual(after[cell],1)
                elif draw<=94:self.assertEqual(after[cell],0x22)
                else:
                    self.assertEqual([after[0x4d1d],after[0x4d1c]],target)
                    self.assertGreater(len(native['randomDraws']),1)
        for queued in (False,True):
            for choices in (None,[0]):
                with self.subTest(scheduler_xp=queued,choices=choices):
                    state,target,cell,index=self.disarm_state()
                    data=bytearray.fromhex(state['data'])
                    struct.pack_into('<HII',data,0x4d04,1,0 if queued else 19,0)
                    for spell in range(36):data[0x63a+spell*12+4]=255
                    if queued:struct.pack_into('<5H',data,0x4de0,1,103,0,0,0)
                    state['data']=data.hex();inputs=dict(target=target)
                    if choices is not None:inputs['spellChoices']=choices
                    native,managed=self.compare(dict(operation='player-disarm',state=state,input=inputs))
                    self.assertEqual(native['pendingSpellChoice'],managed['pendingSpellChoice'])
                    after=bytes.fromhex(native['state']['data'])
                    self.assertEqual(struct.unpack_from('<H',after,0x32a)[0],0x35 if choices is None else 0)
                    self.assertEqual(after[cell],0x22 if queued else 1)

    def test_disarm_preserves_retained_object_and_interrupts_before_roll(self):
        state,target,cell,index=self.disarm_state()
        data=bytes.fromhex(state['data']);handle=struct.unpack_from('<H',data,0x4960+index*2)[0]
        trap=bytearray.fromhex(state['records'][str(handle)]);trap[4]|=128
        for offset in (0,2):
            source_index=next(i for i in range(1,256) if i!=index and (h:=struct.unpack_from('<H',data,0x4960+i*2)[0]) and struct.unpack_from('<H',bytes.fromhex(state['records'][str(h)]),offset)[0])
            source_handle=struct.unpack_from('<H',data,0x4960+source_index*2)[0];old=bytearray.fromhex(state['records'][str(source_handle)])
            trap[offset:offset+2]=old[offset:offset+2];old[offset:offset+2]=bytes(2);state['records'][str(source_handle)]=old.hex()
        actor=struct.unpack_from('<H',trap)[0];raw=bytearray.fromhex(state['records'][str(actor)]);raw[22:24]=bytes((target[1],target[0]));state['records'][str(actor)]=raw.hex()
        trap[5]=4;trap[6:8]=bytes((23,42));state['records'][str(handle)]=trap.hex()
        # Zero observation radius is a valid blindness state; the retained adjacent actor is not detected by0fe0.
        data=bytearray(data);struct.pack_into('<H',data,0x4d20,0);state['data']=data.hex()
        native,_=self.compare(dict(operation='player-disarm',state=state,input=dict(target=target)))
        expected=bytes(trap[:4])+bytes((128,))+bytes(trap[5:])
        self.assertEqual(bytes.fromhex(native['state']['records'][str(handle)]),expected)
        for health in (1,100):
            state,target,cell,index=self.disarm_state();data=bytearray.fromhex(state['data']);clock=struct.unpack_from('<I',data,0x3cfa)[0]
            struct.pack_into('<H',data,0x4cfc,health)
            registry=bytes.fromhex(state['records'][str(struct.unpack_from('<H',data,0x4eba)[0])])
            for i in range(struct.unpack_from('<H',registry)[0]):
                actor=struct.unpack_from('<H',registry,4+i*2)[0];raw=bytearray.fromhex(state['records'][str(actor)])
                struct.pack_into('<I',raw,14,clock+1);state['records'][str(actor)]=raw.hex()
            actor=struct.unpack_from('<H',registry,4)[0]
            raw=bytearray.fromhex(state['records'][str(actor)]);raw[22:24]=bytes((target[1],target[0]));state['records'][str(actor)]=raw.hex()
            for other_index in range(1,256):
                other_handle=struct.unpack_from('<H',data,0x4960+other_index*2)[0]
                if not other_handle:continue
                obj=bytearray.fromhex(state['records'][str(other_handle)])
                if struct.unpack_from('<H',obj)[0]==actor:obj[:2]=bytes(2);state['records'][str(other_handle)]=obj.hex()
            trap_handle=struct.unpack_from('<H',data,0x4960+index*2)[0];obj=bytearray.fromhex(state['records'][str(trap_handle)])
            struct.pack_into('<H',obj,0,actor);state['records'][str(trap_handle)]=obj.hex();struct.pack_into('<H',data,0x4d20,1)
            state['data']=data.hex()
            native,_=self.compare(dict(operation='player-disarm',state=state,input=dict(target=target)))
            turn,_=self.compare(dict(operation='turn',state=state,input=dict(elapsed=600,stop=True)))
            self.assertEqual(turn['result'],0)
            self.assertEqual(native['randomDraws'],turn['randomDraws'])
            self.assertEqual(bytes.fromhex(native['state']['data'])[cell],0x22)
            self.assertIn('interrupt',native['messages'][-1].lower())

    def test_disarm_town_trap_dependency_refuses_atomically(self):
        # Retain the development counterexample:1088:0b70 is not admitted on town floors.
        # Disarm itself is recovered, but this existing trap dependency is not general.
        seed=next(seed for seed in range(65536) if ((((seed*69069+1)&0xffffffff)>>16)*100)>>16==95)
        state,target,cell,index=self.disarm_state(dexterity=0,seed=seed)
        request=dict(operation='player-disarm',state=state,input=dict(target=target))
        native=step(request);managed=self.managed_step(request)
        self.assertIn('trap or its destination',managed['unsupported'])
        self.assertIn('set off',native['messages'][1].lower())
        before=bytes.fromhex(state['data']);after=bytes.fromhex(managed['state']['data'])
        self.assertEqual(before[0xce2:0x3ce2],after[0xce2:0x3ce2])
        self.assertEqual(before[0x3cfa:0x3cfe],after[0x3cfa:0x3cfe])
        self.assertEqual(before[0x4cfc:0x4d04],after[0x4cfc:0x4d04])
        self.assertEqual(before[0x4eb2:0x4eb6],after[0x4eb2:0x4eb6])
        self.assertEqual(managed['randomDraws'],[])
        self.assertEqual(struct.unpack_from('<H',after,0x32a)[0],0x35)
        pending=self.managed_step(dict(operation='player-disarm',state=state,input=dict(stage='begin')))
        self.assertEqual(managed['state'],pending['state'])

    def test_disarm_initial_target_priority_visibility_and_cursor(self):
        for scenario in ('priority','cursor','hidden-cursor','hidden-first','all-hidden','none','self'):
            state,east,cell,index=self.disarm_state();data=bytearray.fromhex(state['data'])
            player=[data[0x4d1d],data[0x4d1c]];north=[player[0],player[1]-1]
            target_cell=0xce2+(north[1]*64+north[0])*3
            other=next(i for i in range(1,256) if struct.unpack_from('<H',data,0x4960+i*2)[0]==0)
            handle=state['nextHandle'];state['nextHandle']+=2;state['records'][str(handle)]=bytes((0,0,0,0,1,0,0,0)).hex()
            struct.pack_into('<H',data,0x4960+other*2,handle);data[target_cell:target_cell+3]=bytes((0x3d,1,other))
            inputs=dict(stage='begin');expected=east
            if scenario in ('cursor','hidden-cursor'):inputs['cursor']=north;expected=north
            if scenario=='hidden-cursor':data[target_cell+1]|=16
            if scenario in ('hidden-first','all-hidden'):data[cell+1]|=16;expected=north
            if scenario=='all-hidden':data[target_cell+1]|=16;expected=player
            if scenario=='none':data[cell]=1;data[target_cell]=1;expected=player
            if scenario=='self':
                own=0xce2+(player[1]*64+player[0])*3;data[own:own+3]=data[cell:cell+3];data[cell:cell+3]=bytes((1,0,0));inputs['cursor']=player;expected=player
            state['data']=data.hex()
            with self.subTest(scenario=scenario):
                native,_=self.compare(dict(operation='player-disarm',state=state,input=inputs))
                self.assertEqual(native['disarmTarget'],expected)
                self.assertEqual(native['randomDraws'],[])

    def test_player_door_actions_compare_native_routines_and_scaled_scheduler(self):
        trace = self.troll_traces[0]
        source = trace['before']
        data = bytearray.fromhex(source['data'])
        player_x, player_y = data[0x4d1d], data[0x4d1c]
        x, y = player_x + 1, player_y
        self.assertLess(x, 64)
        cell = 0xce2 + (y * 64 + x) * 3
        cases = [(11, x, y, 0x10, 0, 0, 0x11), (22, x, y, 0x11, 0, 0, 0x10),
                 (24, x, y, 0x10, 0, 0, 0x11), (24, x, y, 0x11, 0, 0, 0x10),
                 (24, x, y, 0x01, 0, 0, 0x01),
                 (11, x, y, 0x01, 0, 0, 0x01), (11, player_x + 2, player_y, 0x10, 0, 0, 0x10),
                 (22, player_x, player_y, 0x11, 0, 0, 0x11),
                 (24, player_x, player_y, 0x10, 0, 0, 0x10)]
        for action, target_x, target_y, terrain, object_actor, object_contents, expected in cases:
            with self.subTest(action=action, target=(target_x, target_y), terrain=terrain):
                state = dict(source); state['records'] = dict(source['records'])
                current = bytearray.fromhex(source['data'])
                target_cell = 0xce2 + (target_y * 64 + target_x) * 3
                current[target_cell] = terrain; current[target_cell + 2] = 0
                if object_actor or object_contents:
                    object_index = 1
                    handle = struct.unpack_from('<H', current, 0x4960 + object_index * 2)[0]
                    self.assertNotEqual(handle, 0)
                    record = bytearray.fromhex(state['records'][str(handle)])
                    struct.pack_into('<HH', record, 0, object_actor, object_contents)
                    state['records'][str(handle)] = record.hex(); current[target_cell + 2] = object_index
                state['data'] = current.hex()
                request = dict(operation='player-door', state=state,
                               input=dict(action=action, x=target_x, y=target_y))
                native, managed = self.compare(request)
                self.assertEqual(bytes.fromhex(native['state']['data'])[target_cell], expected)
                self.assertEqual(bytes.fromhex(managed['state']['data'])[target_cell], expected)
        for object_actor, object_contents in ((trace['actor'], 0), (0, 1)):
            with self.subTest(object_actor=object_actor, object_contents=object_contents):
                state = dict(source); state['records'] = dict(source['records'])
                current = bytearray.fromhex(source['data']); current[cell] = 0x11; current[cell + 2] = 1
                handle = struct.unpack_from('<H', current, 0x4962,)[0]
                self.assertNotEqual(handle, 0)
                record = bytearray.fromhex(state['records'][str(handle)])
                struct.pack_into('<HH', record, 0, object_actor, object_contents)
                state['records'][str(handle)] = record.hex(); state['data'] = current.hex()
                for action in (22, 24):
                    native, managed = self.compare(dict(operation='player-door', state=state, input=dict(action=action, x=x, y=y)))
                    expected = 0x11 if object_actor or action == 22 else 0x10
                    self.assertEqual(bytes.fromhex(native['state']['data'])[cell], expected)
                    self.assertEqual(bytes.fromhex(managed['state']['data'])[cell], expected)
        for terrain in range(256):
            with self.subTest(open_terrain=terrain):
                state = dict(source); current = bytearray.fromhex(source['data'])
                target_cell = 0xce2 + (y * 64 + x) * 3
                current[target_cell] = terrain; current[target_cell + 2] = 0; state['data'] = current.hex()
                self.compare(dict(operation='player-door', state=state, input=dict(action=11, x=x, y=y)))

    def test_queued_door_actions_dispatch_through_native_and_managed_sessions(self):
        source = self.troll_traces[0]['before']
        original = bytes.fromhex(source['data'])
        x, y = original[0x4d1d] + 1, original[0x4d1c]
        for action, terrain, expected in ((11, 0x10, 0x11), (22, 0x11, 0x10)):
            with self.subTest(action=action, terrain=terrain):
                state = dict(source, records=dict(source['records']))
                data = bytearray(original)
                cell = 0xce2 + (y * 64 + x) * 3
                data[cell], data[cell + 2] = terrain, 0
                state['data'] = data.hex()
                native, managed = self.compare(dict(operation='queued-door', state=state,
                                                    input=dict(action=action, x=x, y=y)))
                self.assertEqual(bytes.fromhex(native['state']['data'])[cell], expected)
                self.assertEqual(bytes.fromhex(managed['state']['data'])[cell], expected)

    def test_thief_handler_states_run_through_native_and_managed_scheduler(self):
        for trace in self.thief_traces:
            with self.subTest(scenario=trace['scenario']['name']):
                self.compare(dict(state=trace['before'], input=dict(elapsed=1, stop=False)))
        for scenario in ('wake-and-steal-item', 'steal-nested-item', 'steal-coins', 'escape-and-arm-cooldown'):
            trace = next(item for item in self.thief_traces if item['scenario']['name'] == scenario)
            for seed in (1, 0x12345678, 0xffffffff):
                with self.subTest(scenario=scenario, seed=seed):
                    state = dict(trace['before'])
                    data = bytearray.fromhex(state['data'])
                    struct.pack_into('<I', data, 0x4eb2, seed)
                    state['data'] = data.hex()
                    self.compare(dict(state=state, input=dict(elapsed=1, stop=False)))

    def test_thief_currency_capacity_rejection_reports_purse_warning(self):
        trace = next(item for item in self.thief_traces if item['scenario']['name'] == 'steal-coins')
        state = dict(trace['before'])
        state['records'] = dict(state['records'])
        data = bytearray.fromhex(state['data'])
        struct.pack_into('<I', data, 0x4eb2, 0x12345678)
        actor = bytes.fromhex(state['records'][str(trace['actor'])])
        inventory = struct.unpack_from('<H', actor, 8)[0]
        purse = struct.unpack_from('<H', bytes.fromhex(state['records'][str(inventory)]), 43)[0]
        purse_record = bytearray.fromhex(state['records'][str(purse)])
        struct.pack_into('<II', purse_record, 20, *struct.unpack_from('<II', purse_record, 12))
        state['records'][str(purse)] = purse_record.hex()
        state['data'] = data.hex()
        native, _ = self.compare(dict(state=state, input=dict(elapsed=1, stop=False)))
        self.assertEqual(native['messages'], ["It's too heavy for your Purse"] * 3 + ['Your purse feels lighter...'])

    def test_reserved_thief_escape_seeds_match_native_scheduler(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-thief-escape-held-out-reservation.json').read_text())
        self.assertEqual(len(reservation['cases']), 14)
        trace = next(item for item in self.thief_traces
                     if item['scenario']['name'] == reservation['sourceScenario'])
        random_draws = 0
        for case in reservation['cases']:
            with self.subTest(case=case['id'], seed=case['seed']):
                state = dict(trace['before'])
                state['records'] = dict(state['records'])
                data = bytearray.fromhex(state['data'])
                struct.pack_into('<I', data, 0x4eb2, case['seed'])
                if 'blockedRectangle' in case:
                    left, top, right, bottom = case['blockedRectangle']
                    width, height = struct.unpack_from('<HH', data, 0x0480)
                    actor = bytes.fromhex(state['records'][str(trace['actor'])])
                    protected = {(data[0x4d1d], data[0x4d1c]), (actor[23], actor[22])}
                    changed = 0
                    for y in range(top, bottom + 1):
                        for x in range(left, right + 1):
                            if x >= width or y >= height or (x, y) in protected:
                                continue
                            cell = 0xce2 + (y * 64 + x) * 3
                            if data[cell + 2] != 0:
                                continue
                            data[cell:cell + 2] = b'\x05\x00'
                            changed += 1
                    self.assertGreater(changed, 0)
                state['data'] = data.hex()
                native, _ = self.compare(dict(state=state, input=dict(elapsed=1, stop=False)))
                random_draws += len(native['randomDraws'])
                if 'blockedRectangle' in case:
                    after = bytes.fromhex(native['state']['records'][str(trace['actor'])])
                    self.assertNotEqual((after[23], after[22]), (actor[23], actor[22]))
        print(f'PASS held-out Thief escape: 12 seed variants and two reserved wall-topology states, {random_draws} ordered RNG draws, native gameplay/heap/message parity.')

    def test_reserved_thief_escape_new_topologies_match_native(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-thief-escape-topology-held-out-reservation.json').read_text())
        self.assertEqual(reservation['status'], 'validated')
        trace = next(item for item in self.thief_traces if item['scenario']['name'] == reservation['sourceScenario'])
        random_draws = 0
        for case in reservation['cases']:
            with self.subTest(case=case['id']):
                state = dict(trace['before'])
                state['records'] = dict(trace['before']['records'])
                data = bytearray.fromhex(state['data'])
                struct.pack_into('<I', data, 0x4eb2, case['seed'])
                left, top, right, bottom = case['blockedRectangle']
                actor = bytes.fromhex(state['records'][str(trace['actor'])])
                protected = {(data[0x4d1d], data[0x4d1c]), (actor[23], actor[22])}
                changed = 0
                for y in range(top, bottom + 1):
                    for x in range(left, right + 1):
                        if x >= 48 or y >= 40 or (x, y) in protected:
                            continue
                        cell = 0xce2 + (y * 64 + x) * 3
                        if data[cell + 2] == 0:
                            data[cell:cell + 2] = b'\x05\x00'
                            changed += 1
                self.assertGreater(changed, 0)
                state['data'] = data.hex()
                native, _ = self.compare(dict(state=state, input=dict(elapsed=1, stop=False)))
                random_draws += len(native['randomDraws'])
        self.assertEqual(len(reservation['cases']), 2)
        print(f'PASS held-out Thief escape north/south topology: two reserved cases, {random_draws} ordered RNG draws, native gameplay/heap/message parity.')

    def test_reserved_thief_escape_no_candidate_fallback(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-thief-escape-fallback-held-out-reservation.json').read_text())
        self.assertEqual(reservation['status'], 'validated')
        trace = next(item for item in self.thief_traces if item['scenario']['name'] == reservation['sourceScenario'])
        case = reservation['cases'][0]
        state = dict(trace['before'])
        state['records'] = dict(trace['before']['records'])
        data = bytearray.fromhex(state['data'])
        struct.pack_into('<I', data, 0x4eb2, case['seed'])
        actor = bytes.fromhex(state['records'][str(trace['actor'])])
        origin = (actor[23], actor[22])
        player = (data[0x4d1d], data[0x4d1c])
        actor_cell = 0xce2 + (origin[1] * 64 + origin[0]) * 3
        actor_index = data[actor_cell + 2]
        self.assertNotEqual(actor_index, 0)
        actor_map_handle = struct.unpack_from('<H', data, 0x4960 + actor_index * 2)[0]
        self.assertNotEqual(actor_map_handle, 0)
        for y in range(40):
            for x in range(48):
                cell = 0xce2 + (y * 64 + x) * 3
                if (x, y) in (origin, player):
                    continue
                data[cell:cell + 3] = b'\x05\x00\x00'
        data[actor_cell] = 1
        data[actor_cell + 2] = actor_index
        state['data'] = data.hex()
        native, managed = self.compare(dict(state=state, input=dict(elapsed=1, stop=False)))
        self.assertEqual([draw['bound'] for draw in native['randomDraws']], [3, 40, 48, 40, 48])
        self.assertEqual(native['randomDraws'][0]['value'], 0)
        native_data = bytes.fromhex(native['state']['data'])
        self.assertEqual(struct.unpack_from('<H', native_data, 0x4960)[0], actor_map_handle)
        self.assertNotEqual(native['state']['records'][str(actor_map_handle)], bytes(8).hex())
        self.assertEqual(managed['state']['records'][str(actor_map_handle)], native['state']['records'][str(actor_map_handle)])
        print(f'PASS held-out Thief no-candidate escape placement, {len(native["randomDraws"])} ordered RNG draws.')

    def test_reserved_thief_nested_inventory_orders_match_native(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-thief-inventory-order-held-out-reservation.json').read_text())
        trace = next(item for item in self.thief_traces if item['scenario']['name'] == reservation['sourceScenario'])
        source = trace['before']
        source_data = bytes.fromhex(source['data'])
        player = struct.unpack_from('<H', source_data, 0x4dea)[0]
        player_record = bytes.fromhex(source['records'][str(player)])
        backpack = struct.unpack_from('<H', player_record, 43 + 4 * 5)[0]
        self.assertEqual(backpack, 0x6002)
        selected, random_draws = set(), 0
        for case in reservation['cases']:
            with self.subTest(case=case['id'], seed=case['seed']):
                state = dict(source)
                state['records'] = dict(source['records'])
                pack = bytearray.fromhex(state['records'][str(backpack)])
                self.assertEqual(struct.unpack_from('<HH', pack, 36), (3, 3))
                for index, handle in enumerate(case['slots']):
                    struct.pack_into('<H', pack, 43 + index * 5, handle)
                state['records'][str(backpack)] = pack.hex()
                data = bytearray(source_data)
                struct.pack_into('<I', data, 0x4eb2, case['seed'])
                state['data'] = data.hex()
                native, _ = self.compare(dict(state=state, input=dict(elapsed=1, stop=False)))
                random_draws += len(native['randomDraws'])
                after = native['state']
                thief = bytes.fromhex(after['records'][str(trace['actor'])])
                thief_inventory = struct.unpack_from('<H', thief, 8)[0]
                inventory = bytes.fromhex(after['records'][str(thief_inventory)])
                inventory_count = struct.unpack_from('<H', inventory, 36)[0]
                inventory_items = [struct.unpack_from('<H', inventory, 43 + index * 5)[0]
                                   for index in range(inventory_count)]
                selected_item = [handle for handle in case['slots'] if handle][case['selectedIndex']]
                self.assertIn(selected_item, inventory_items)
                remaining_pack = bytes.fromhex(after['records'][str(backpack)])
                remaining_count = struct.unpack_from('<H', remaining_pack, 36)[0]
                remaining_items = [struct.unpack_from('<H', remaining_pack, 43 + index * 5)[0]
                                   for index in range(remaining_count)]
                self.assertNotIn(selected_item, remaining_items)
                selected.add(selected_item)
        self.assertEqual(len(reservation['cases']), 5)
        self.assertEqual(len(selected), 3)
        print(f'PASS held-out Thief nested inventory: five slot layouts, {random_draws} ordered RNG draws, native state/message parity.')

    def test_reserved_thief_whole_purse_item_transfer_matches_native(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-thief-whole-purse-held-out-reservation.json').read_text())
        trace = next(item for item in self.thief_traces if item['scenario']['name'] == reservation['sourceScenario'])
        source = trace['before']
        source_data = bytes.fromhex(source['data'])
        player = struct.unpack_from('<H', source_data, 0x4dea)[0]
        purse = struct.unpack_from('<H', bytes.fromhex(source['records'][str(player)]), 43 + 14 * 5)[0]
        random_draws = 0
        for case in reservation['cases']:
            with self.subTest(case=case['id']):
                state = dict(source)
                state['records'] = dict(source['records'])
                player_record = bytearray.fromhex(state['records'][str(player)])
                struct.pack_into('<H', player_record, 43 + 4 * 5, purse)
                struct.pack_into('<H', player_record, 43 + 14 * 5, 0)
                state['records'][str(player)] = player_record.hex()
                data = bytearray(source_data)
                struct.pack_into('<I', data, 0x4eb2, case['seed'])
                state['data'] = data.hex()
                native, _ = self.compare(dict(state=state, input=dict(elapsed=1, stop=False)))
                random_draws += len(native['randomDraws'])
                thief = bytes.fromhex(native['state']['records'][str(trace['actor'])])
                inventory_handle = struct.unpack_from('<H', thief, 8)[0]
                inventory = bytes.fromhex(native['state']['records'][str(inventory_handle)])
                count = struct.unpack_from('<H', inventory, 36)[0]
                children = [struct.unpack_from('<H', inventory, 43 + index * 5)[0] for index in range(count)]
                self.assertIn(purse, children)
        self.assertEqual(random_draws, 4)
        print(f'PASS held-out Thief whole-purse transfer: {len(reservation["cases"])} seeds, {random_draws} ordered RNG draws, native state/message parity.')

    def test_custom_creature_handler_traces_run_through_native_and_managed_scheduler(self):
        paths = ('entity-glob-handler-episode-1.json.gz', 'entity-gruesome-troll-episode-1.json.gz',
                 'entity-giant-bat-episode-1.json.gz', 'entity-manticore-episode-1.json.gz')
        counts = {}
        for filename in paths:
            traces = json.loads(gzip.decompress((ROOT / 'evidence/ghidra' / filename).read_bytes()))['traces']
            for index, trace in enumerate(traces):
                # Native 1058:1e92/1f08 owns DS:4142 as a presentation-only draw latch.
                allowed = {0x4142} if filename == 'entity-manticore-episode-1.json.gz' and trace['spiked'] else set()
                input_state = dict(elapsed=1, stop=False)
                if allowed: input_state['animationClockCentiseconds'] = list(range(0, 102400, 100))
                with self.subTest(handler=filename, index=index, scenario=trace['scenario']):
                    native, managed = self.compare(dict(state=trace['before'], input=input_state),
                                                   allowed_data_differences=allowed)
                    if allowed:
                        self.assertEqual(bytes.fromhex(native['state']['data'])[0x4142], 1)
                        self.assertEqual(bytes.fromhex(managed['state']['data'])[0x4142], 0)
            counts[filename] = len(traces)
        self.assertEqual(counts, {'entity-glob-handler-episode-1.json.gz': 10,
                                  'entity-gruesome-troll-episode-1.json.gz': 96,
                                  'entity-giant-bat-episode-1.json.gz': 96,
                                  'entity-manticore-episode-1.json.gz': 25})

    def test_reserved_custom_handler_states_match_native_scheduler(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-custom-handler-held-out-reservation.json').read_text())
        files = {'glob': 'entity-glob-handler-episode-1.json.gz',
                 'gruesome-troll': 'entity-gruesome-troll-episode-1.json.gz',
                 'giant-bat': 'entity-giant-bat-episode-1.json.gz',
                 'manticore': 'entity-manticore-episode-1.json.gz'}
        traces = {handler: json.loads(gzip.decompress((ROOT / 'evidence/ghidra' / filename).read_bytes()))['traces']
                  for handler, filename in files.items()}
        draws = 0
        for case in reservation['cases']:
            with self.subTest(case=case['id'], handler=case['handler'], seed=case['seed']):
                trace = traces[case['handler']][case['traceIndex']]
                state = dict(trace['before'])
                state['records'] = dict(trace['before']['records'])
                data = bytearray.fromhex(state['data'])
                struct.pack_into('<I', data, 0x4eb2, case['seed'])
                struct.pack_into('<H', data, 0xa4, case['difficulty'])
                struct.pack_into('<HH', data, 0x4cfc, case['playerHealth'], case['playerMaximum'])
                struct.pack_into('<h', data, 0x4d0e, case['defense'])
                data[0x4d28] = case['fatigue']
                for slot in range(11): struct.pack_into('<h', data, 0x4918 + slot * 2, case['resistance'])
                state['data'] = data.hex()
                actor = bytearray.fromhex(state['records'][str(trace['actor'])])
                actor_health = 1 if case['actorHealth'] == 'minimum' else struct.unpack_from('<H', actor, 4)[0]
                struct.pack_into('<H', actor, 2, actor_health)
                state['records'][str(trace['actor'])] = actor.hex()
                input_state = dict(elapsed=1, stop=False)
                allowed = ()
                if case['handler'] == 'manticore':
                    input_state['animationClockCentiseconds'] = list(range(0, 102400, 100))
                    allowed = {0x4142}
                native, _ = self.compare(dict(state=state, input=input_state), allowed_data_differences=allowed)
                draws += len(native['randomDraws'])
        self.assertEqual(len(reservation['cases']), 32)
        self.assertGreater(draws, 0)
        print(f"PASS held-out custom handlers: 32 states across four handlers, {draws} native RNG draws.")

    def test_reserved_custom_sensory_branches_match_native_scheduler(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-custom-sensory-held-out-reservation.json').read_text())
        files = {'glob': 'entity-glob-handler-episode-1.json.gz',
                 'gruesome-troll': 'entity-gruesome-troll-episode-1.json.gz',
                 'giant-bat': 'entity-giant-bat-episode-1.json.gz',
                 'manticore': 'entity-manticore-episode-1.json.gz'}
        traces = {handler: json.loads(gzip.decompress((ROOT / 'evidence/ghidra' / filename).read_bytes()))['traces']
                  for handler, filename in files.items()}
        draws = 0
        for case in reservation['cases']:
            with self.subTest(case=case['id'], branch=case['branch']):
                trace = traces[case['handler']][case['traceIndex']]
                state = dict(trace['before'])
                data = bytearray.fromhex(state['data'])
                struct.pack_into('<I', data, 0x4eb2, case['seed'])
                state['data'] = data.hex()
                input_state = dict(elapsed=1, stop=False)
                allowed = ()
                if case['handler'] == 'manticore':
                    input_state['animationClockCentiseconds'] = list(range(0, 102400, 100))
                    allowed = {0x4142}
                native, _ = self.compare(dict(state=state, input=input_state), allowed_data_differences=allowed)
                draws += len(native['randomDraws'])
                actor = bytes.fromhex(native['state']['records'][str(trace['actor'])])
                before_actor = bytes.fromhex(trace['before']['records'][str(trace['actor'])])
                if case['handler'] in ('glob', 'giant-bat'):
                    self.assertTrue(actor[10] & 1, case['branch'])
                elif case['handler'] == 'gruesome-troll':
                    self.assertEqual(struct.unpack_from('<h', actor, 2)[0], struct.unpack_from('<h', before_actor, 2)[0] + 1)
                    self.assertEqual(struct.unpack_from('<H', actor, 30)[0], (struct.unpack_from('<H', before_actor, 30)[0] + 20) & 0xffff)
                else:
                    self.assertEqual(struct.unpack_from('<H', actor, 30)[0], struct.unpack_from('<H', before_actor, 30)[0],
                                     'blocked sight must suppress Manticore spikes')
        self.assertGreater(draws, 0, 'Reserved sensory branches did not exercise gameplay RNG')
        print(f"PASS held-out custom sensory branches: {len(reservation['cases'])} cases, {draws} native RNG draws.")

    def test_reserved_troll_healing_timer_wrap_matches_native(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-troll-healing-clock-wrap-held-out-reservation.json').read_text())
        traces = json.loads(gzip.decompress((ROOT / 'evidence/ghidra/entity-gruesome-troll-episode-1.json.gz').read_bytes()))['traces']
        trace = traces[6]
        draws = 0
        for case in reservation['cases']:
            with self.subTest(case=case['id']):
                state = dict(trace['before'])
                state['records'] = dict(trace['before']['records'])
                data = bytearray.fromhex(state['data'])
                clock = (struct.unpack_from('<I', data, 0x3cfa)[0] & 0xffff0000) | case['clockLow']
                struct.pack_into('<I', data, 0x3cfa, clock)
                struct.pack_into('<I', data, 0x4eb2, case['seed'])
                state['data'] = data.hex()
                actor = bytearray.fromhex(state['records'][str(trace['actor'])])
                struct.pack_into('<h', actor, 2, 29)
                struct.pack_into('<H', actor, 30, case['timer'])
                actor[10] |= 1
                struct.pack_into('<I', actor, 14, (clock - 1) & 0xffffffff)
                state['records'][str(trace['actor'])] = actor.hex()
                native, _ = self.compare(dict(state=state, input=dict(elapsed=1, stop=False)))
                draws += len(native['randomDraws'])
                after = bytes.fromhex(native['state']['records'][str(trace['actor'])])
                self.assertEqual(struct.unpack_from('<h', after, 2)[0], case['expectedHealth'])
                self.assertEqual(struct.unpack_from('<H', after, 30)[0], case['expectedTimer'])
        self.assertEqual(len(reservation['cases']), 4)
        print(f"PASS held-out Troll timer rollover: {len(reservation['cases'])} clock/timer strata, {draws} ordered RNG draws.")

    def test_creature_turns_with_varied_rng_states(self):
        draw_counts = set()
        for index in (0, 3):
            for seed in (1, 0x12345678, 0xffffffff):
                with self.subTest(index=index, seed=seed):
                    state = dict(self.traces[index]['before'])
                    data = bytearray.fromhex(state['data'])
                    struct.pack_into('<I', data, 0x4eb2, seed)
                    state['data'] = data.hex()
                    native, _ = self.compare(dict(state=state, input=dict(elapsed=25, stop=False)))
                    draw_counts.add(len(native['randomDraws']))
        self.assertGreater(len(draw_counts), 1, 'RNG variants did not exercise different draw paths')

    def test_native_default_special_attack_dispatch_indices(self):
        trace = self.traces[0]
        original = trace['before']
        data = bytes.fromhex(original['data'])
        registry = struct.unpack_from('<H', data, 0x4eba)[0]
        actor = struct.unpack_from('<H', bytes.fromhex(original['records'][str(registry)]), 4)[0]
        outcomes, random_draws = set(), 0
        # These indices take native1090:224c's default/no-effect arm when descriptor byte0 bit0 is set.
        for index in (0, 1, 2, 3, 4, 13, 20, 21, 22, 25, 28, 29, 30, 31, 32, 34):
            for seed in (0, 1, 0xffffffff):
                for hit_byte, resistance in ((0, -1), (0, 0), (0, 1), (0x80, 1)):
                    with self.subTest(attack_index=index, seed=seed, hit_byte=hit_byte, resistance=resistance):
                        state = dict(original)
                        state['records'] = dict(original['records'])
                        entity = bytearray.fromhex(state['records'][str(actor)])
                        entity[10], entity[11], entity[19], entity[20] = 0x0f, 0, 0, 1
                        entity[34:38] = bytes((1, index * 2, hit_byte, 0x21))
                        state['records'][str(actor)] = entity.hex()
                        data = bytearray.fromhex(state['data'])
                        struct.pack_into('<I', data, 0x4eb2, seed)
                        for slot in range(11):
                            struct.pack_into('<h', data, 0x4918 + slot * 2, resistance)
                        state['data'] = data.hex()
                        native, _ = self.compare(dict(state=state, input=dict(elapsed=50, stop=False)))
                        outcomes.add(any('missed you!' in message for message in native['messages']))
                        random_draws += len(native['randomDraws'])
        self.assertEqual(outcomes, {False, True}, 'Special default arm did not cover both hit and miss outcomes')
        self.assertGreater(random_draws, 0, 'Special default arm did not consume hit-check RNG')

    def test_special_attack_index_nine_matches_selector_and_flag_dispatch(self):
        trace = self.traces[0]
        original = trace['before']
        registry = struct.unpack_from('<H', bytes.fromhex(original['data']), 0x4eba)[0]
        actor = struct.unpack_from('<H', bytes.fromhex(original['records'][str(registry)]), 4)[0]
        exercised = set()
        for selector, hit_flags, seed in ((selector, flags, selector * 17 + flags)
                                          for selector in range(4, 20)
                                          for flags in (0, 1)):
            with self.subTest(selector=selector, hit_flags=hit_flags, seed=seed):
                state = dict(original)
                state['records'] = dict(original['records'])
                entity = bytearray.fromhex(state['records'][str(actor)])
                entity[10], entity[11], entity[19], entity[20] = 0x0f, 0, 0, 1
                entity[34:38] = bytes((3, 18, hit_flags, (selector - 4) << 4 | 1))
                state['records'][str(actor)] = entity.hex()
                data = bytearray.fromhex(state['data'])
                struct.pack_into('<I', data, 0x4eb2, seed)
                struct.pack_into('<hh', data, 0x4d00, 30, 40)
                struct.pack_into('<h', data, 0x4d04, 10)
                state['data'] = data.hex()
                native, _ = self.compare(dict(state=state, input=dict(elapsed=50, stop=False)))
                self.assertEqual(len(native['randomDraws']), 2, 'One hit roll and one d3 roll are required')
                after = bytes.fromhex(native['state']['data'])
                messages = native['messages']
                resisted = any('resist the attack' in message or 'vulnerable to the attack' in message
                               for message in messages)
                before = bytes.fromhex(state['data'])
                if selector == 10:
                    self.assertEqual(after[0x4d04:0x4d08], before[0x4d04:0x4d08])
                if selector not in (4, 5, 6, 7, 10, 11, 12):
                    self.assertEqual(after[0x4ce8:0x4d08], bytes.fromhex(state['data'])[0x4ce8:0x4d08])
                if selector in (4, 5, 6, 7) and not resisted and any('You feel' in message for message in messages):
                    exercised.add(selector)
                elif selector == 10 and not resisted:
                    exercised.add(selector)
                elif selector == 11 and not resisted:
                    exercised.add(selector)
                elif selector == 12 and any(message.startswith(('You lose', 'You gain')) for message in messages):
                    exercised.add(selector)
                elif selector not in (4, 5, 6, 7, 10, 11, 12) and not resisted:
                    exercised.add(selector)
        self.assertEqual(exercised, set(range(4, 20)))

    def test_nondefault_melee_effect_arms_match_across_seeds_hits_and_resistances(self):
        original = self.traces[0]['before']
        registry = struct.unpack_from('<H', bytes.fromhex(original['data']), 0x4eba)[0]
        actor = struct.unpack_from('<H', bytes.fromhex(original['records'][str(registry)]), 4)[0]
        for attack_index, seed, hit_byte, resistance in (
            (8, 1, 0, -1), (14, 0x12345678, 0x80, 0), (27, 1, 0, 1),
            (33, 1, 0x80, 0), (35, 0x12345678, 0x81, -1)):
            with self.subTest(attack_index=attack_index, seed=seed, hit_byte=hit_byte, resistance=resistance):
                state = dict(original)
                state['records'] = dict(original['records'])
                entity = bytearray.fromhex(state['records'][str(actor)])
                entity[10], entity[11], entity[19], entity[20] = 0x0f, 0, 0, 1
                struct.pack_into('<H', entity, 2, 600)
                state['records'][str(actor)] = entity.hex()
                data = bytearray.fromhex(state['data'])
                struct.pack_into('<I', data, 0x4eb2, seed)
                struct.pack_into('<H', data, 0x98, 2)
                struct.pack_into('<H', data, 0x4d0a, 5000)
                struct.pack_into('<HHH', data, 0x4d00, 300, 500, 100)
                struct.pack_into('<HH', data, 0x4cfc, 100, 120)
                for slot in range(11): struct.pack_into('<h', data, 0x4918 + slot * 2, resistance)
                state['data'] = data.hex()
                native, _ = self.compare(dict(operation='creature-melee', state=state,
                    input=dict(actor=actor, descriptor=bytes((3, attack_index * 2, hit_byte, 0x61)).hex(), charge=False)))
                after = bytes.fromhex(native['state']['data'])
                if attack_index == 8: self.assertIn('life drain away', ' '.join(native['messages']))
                elif attack_index == 14: self.assertNotEqual(struct.unpack_from('<H', after, 0x4d00)[0], 300)
                elif attack_index == 27: self.assertNotEqual(struct.unpack_from('<H', after, 0x506)[0], 0)
                elif attack_index == 33: self.assertEqual(struct.unpack_from('<HH', after, 0x32c), (0x39, 600))
                elif attack_index == 35: self.assertLess(struct.unpack_from('<H', after, 0x4cfc)[0], 100)

    def test_direct_melee_dispatch_accounts_for_all_36_effect_indices(self):
        original = self.traces[0]['before']
        registry = struct.unpack_from('<H', bytes.fromhex(original['data']), 0x4eba)[0]
        actor = struct.unpack_from('<H', bytes.fromhex(original['records'][str(registry)]), 4)[0]
        outcomes = {index: set() for index in range(36)}
        for index in range(36):
            for seed, hit_byte, resistance, charge in ((0xffffffff, 0, -1, False), (0x12345678, 0x80, 0, True),
                                                       (0xffffffff, 0x81, 1, False)):
                with self.subTest(index=index, seed=seed, hit_byte=hit_byte, resistance=resistance, charge=charge):
                    state = dict(original)
                    state['records'] = dict(original['records'])
                    entity = bytearray.fromhex(state['records'][str(actor)])
                    entity[10], entity[11], entity[19], entity[20] = 15, 0, 0, 1
                    struct.pack_into('<H', entity, 2, 600)
                    state['records'][str(actor)] = entity.hex()
                    data = bytearray.fromhex(state['data'])
                    struct.pack_into('<H', data, 0x98, 2)
                    struct.pack_into('<I', data, 0x4eb2, seed)
                    struct.pack_into('<H', data, 0x4d0a, 5000)
                    struct.pack_into('<HH', data, 0x4cfc, 100, 120)
                    struct.pack_into('<HH', data, 0x4d00, 300, 500)
                    struct.pack_into('<h', data, 0x4d0e, 0)
                    for slot in range(11): struct.pack_into('<h', data, 0x4918 + slot * 2, resistance)
                    state['data'] = data.hex()
                    native, _ = self.compare(dict(operation='creature-melee', state=state,
                        input=dict(actor=actor, descriptor=bytes((3, index * 2, hit_byte, 0x41)).hex(), charge=charge)))
                    outcomes[index].add('miss' if any('miss' in message.lower() for message in native['messages']) else 'hit')
        for index, result in outcomes.items():
            with self.subTest(index=index): self.assertEqual(result, {'hit', 'miss'})

    def test_reserved_melee_index36_matches_native_switch_default(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-melee-index36-held-out-reservation.json').read_text())
        self.assertIn(reservation['status'], ('reserved-not-run', 'validated'))
        traces = json.loads(gzip.decompress((ROOT / 'evidence/ghidra/entity-glob-handler-episode-1.json.gz').read_bytes()))['traces']
        trace = traces[0]
        draws = 0
        for case in reservation['cases']:
            with self.subTest(case=case['id']):
                state = dict(trace['before'])
                state['records'] = dict(trace['before']['records'])
                data = bytearray.fromhex(state['data'])
                struct.pack_into('<I', data, 0x4eb2, case['seed'])
                for slot in range(11): struct.pack_into('<h', data, 0x4918 + slot * 2, case['resistance'])
                state['data'] = data.hex()
                descriptor = bytes((case['flags'], 72, case['hitByte'], case['damageByte'])).hex()
                native, _ = self.compare(dict(operation='creature-melee', state=state,
                    input=dict(actor=trace['actor'], descriptor=descriptor, charge=case['charge'])))
                draws += len(native['randomDraws'])
                self.assertEqual(native['messages'], [])
        self.assertGreater(draws, 0)
        print(f"PASS held-out melee index36 native default: {len(reservation['cases'])} cases, {draws} ordered RNG draws.")

    def test_direct_melee_special_arms_match_native_at_arithmetic_limits(self):
        original = self.traces[0]['before']
        registry = struct.unpack_from('<H', bytes.fromhex(original['data']), 0x4eba)[0]
        actor = struct.unpack_from('<H', bytes.fromhex(original['records'][str(registry)]), 4)[0]
        for index in (8, 9, 14, 23, 24, 26, 27, 33, 35):
            for flags, hit_byte, damage_byte, resistance in ((1, 0x80, 0x01, -1), (0xff, 0x8f, 0xff, 1)):
                with self.subTest(index=index, flags=flags, damage_byte=damage_byte, resistance=resistance):
                    state = dict(original)
                    state['records'] = dict(original['records'])
                    entity = bytearray.fromhex(state['records'][str(actor)])
                    entity[10], entity[11], entity[19], entity[20] = 15, 0, 0, 1
                    struct.pack_into('<H', entity, 2, 0x7fff)
                    state['records'][str(actor)] = entity.hex()
                    data = bytearray.fromhex(state['data'])
                    struct.pack_into('<H', data, 0x98, 2)
                    struct.pack_into('<I', data, 0x4eb2, 0xffffffff)
                    struct.pack_into('<I', data, 0x4d0a, 0xffffffff)
                    struct.pack_into('<HH', data, 0x4cfc, 0x7fff, 0x7fff)
                    struct.pack_into('<HH', data, 0x4d00, 0xffff, 0xffff)
                    for slot in range(11): struct.pack_into('<h', data, 0x4918 + slot * 2, resistance)
                    state['data'] = data.hex()
                    descriptor = bytes((flags, index * 2, hit_byte, damage_byte)).hex()
                    self.compare(dict(operation='creature-melee', state=state,
                        input=dict(actor=actor, descriptor=descriptor, charge=False)))

    def test_direct_melee_matches_each_shipped_descriptor_in_native_species_traces(self):
        seen = set()
        for trace in self.traces:
            species = trace['species']
            if species in seen: continue
            seen.add(species)
            state = trace['before']
            data = bytes.fromhex(state['data'])
            records = state['records']
            registry = struct.unpack_from('<H', data, 0x4eba)[0]
            actor = struct.unpack_from('<H', bytes.fromhex(records[str(registry)]), 4)[0]
            entity = bytes.fromhex(records[str(actor)])
            for index in range(entity[18]):
                descriptor = entity[34 + index * 4:38 + index * 4]
                with self.subTest(species=species, descriptor=index, bytes=descriptor.hex()):
                    self.compare(dict(operation='creature-melee', state=state,
                        input=dict(actor=actor, descriptor=descriptor.hex(), charge=False)))
        self.assertEqual(len(seen), 20)

    def test_direct_melee_matches_every_original_creature_template_descriptor(self):
        native = runpy.run_path(str(Path(__file__).with_name('native_episode_one.py')))
        code = native['segments'][19]['original']
        species = []
        species_count = struct.unpack_from('<H', code, 0x99c + 16 * 2)[0] + struct.unpack_from('<H', code, 0x276 + 16 * 2)[0]
        for identifier in range(species_count):
            pointer = struct.unpack_from('<H', code, 0xa96 + identifier * 2)[0]
            if pointer:
                length = 34 + code[pointer + 18] * 4
                self.assertLessEqual(pointer + length, len(code))
                self.assertEqual(code[pointer + 1], identifier)
                species.append((identifier, code[pointer + 18]))
        self.assertEqual(len(species), 51)
        state = self.traces[0]['before']
        cases = 0
        for identifier, attacks in species:
            for descriptor_index in range(attacks):
                with self.subTest(species=identifier, descriptor=descriptor_index):
                    self.compare(dict(operation='creature-template-melee', state=state,
                        input=dict(species=identifier, descriptorIndex=descriptor_index, charge=False)))
                    cases += 1
        self.assertGreaterEqual(cases, len(species))

    def test_shipped_melee_descriptors_match_across_generated_valid_player_states(self):
        native = runpy.run_path(str(Path(__file__).with_name('native_episode_one.py')))
        code = native['segments'][19]['original']
        species_count = struct.unpack_from('<H', code, 0x99c + 16 * 2)[0] + struct.unpack_from('<H', code, 0x276 + 16 * 2)[0]
        base = self.traces[0]['before']
        variants = ((1, 1, 0, -1, 0, 20, 20), (0x7fff, 0x7fff, 0x7fff, 1, 3, 42, 42))
        cases = 0
        for species in range(species_count):
            pointer = struct.unpack_from('<H', code, 0xa96 + species * 2)[0]
            if not pointer: continue
            length = 34 + code[pointer + 18] * 4
            template = bytes(code[pointer:pointer + length])
            for descriptor_index in range(template[18]):
                descriptor = template[34 + descriptor_index * 4:38 + descriptor_index * 4]
                for variant_index, (health, max_health, defense, resistance, difficulty, player_x, player_y) in enumerate(variants):
                    with self.subTest(species=species, descriptor=descriptor_index, variant=variant_index):
                        state = dict(base)
                        state['records'] = dict(base['records'])
                        actor = state['nextHandle']
                        state['nextHandle'] += 2
                        entity = bytearray(template)
                        struct.pack_into('<H', entity, 28, actor)
                        rolls = struct.unpack_from('<H', entity, 4)[0]
                        actor_health = struct.unpack_from('<H', entity, 2)[0] + (rolls * (5 if variant_index else 0))
                        struct.pack_into('<HH', entity, 2, actor_health, actor_health)
                        state['records'][str(actor)] = entity.hex()
                        data = bytearray.fromhex(state['data'])
                        struct.pack_into('<I', data, 0x4eb2, 0xffffffff if variant_index == 0 else 0x12345678)
                        struct.pack_into('<HH', data, 0x4cfc, health, max_health)
                        struct.pack_into('<h', data, 0x4d0e, defense)
                        struct.pack_into('<H', data, 0x4c60, difficulty)
                        data[0x4d1d], data[0x4d1c] = player_x, player_y
                        for slot in range(11): struct.pack_into('<h', data, 0x4918 + slot * 2, resistance)
                        state['data'] = data.hex()
                        self.compare(dict(operation='creature-melee', state=state,
                            input=dict(actor=actor, descriptor=descriptor.hex(), charge=False)))
                        cases += 1
        self.assertEqual(cases, 192)

    def test_reserved_held_out_melee_matrix(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-melee-held-out-reservation.json').read_text())
        self.assertIn(reservation['status'], ('reserved-not-run', 'reserved-awaiting-validation', 'validated'))
        native = runpy.run_path(str(Path(__file__).with_name('native_episode_one.py')))
        code = native['segments'][19]['original']
        base = self.traces[0]['before']
        random_draws = 0
        for case in reservation['cases']:
            species = case['species']
            pointer = struct.unpack_from('<H', code, 0xa96 + species * 2)[0]
            self.assertNotEqual(pointer, 0)
            length = 34 + code[pointer + 18] * 4
            template = bytes(code[pointer:pointer + length])
            descriptor_index = case['descriptorIndex']
            self.assertLess(descriptor_index, template[18])
            with self.subTest(case=case['id'], species=species, descriptor=descriptor_index):
                state = dict(base)
                state['records'] = dict(base['records'])
                actor = state['nextHandle']
                state['nextHandle'] += 2
                entity = bytearray(template)
                struct.pack_into('<H', entity, 28, actor)
                rolls = struct.unpack_from('<H', entity, 4)[0]
                actor_health = struct.unpack_from('<H', entity, 2)[0] + rolls * case['actorRoll']
                struct.pack_into('<HH', entity, 2, actor_health, actor_health)
                state['records'][str(actor)] = entity.hex()
                data = bytearray.fromhex(state['data'])
                struct.pack_into('<I', data, 0x4eb2, case['seed'])
                struct.pack_into('<HH', data, 0x4cfc, case['playerHealth'], case['playerMaximum'])
                struct.pack_into('<h', data, 0x4d0e, case['defense'])
                struct.pack_into('<H', data, 0x4c60, case['difficulty'])
                data[0x4d1d], data[0x4d1c] = case['playerX'], case['playerY']
                for slot in range(11): struct.pack_into('<h', data, 0x4918 + slot * 2, case['resistance'])
                state['data'] = data.hex()
                descriptor = template[34 + descriptor_index * 4:38 + descriptor_index * 4]
                native_result, _ = self.compare(dict(operation='creature-melee', state=state,
                    input=dict(actor=actor, descriptor=descriptor.hex(), charge=False)))
                random_draws += len(native_result['randomDraws'])
        self.assertEqual(len(reservation['cases']), 32)
        self.assertGreater(random_draws, 0)
        self.held_out_melee_random_draws = random_draws

    def test_existing_dungeon_scheduler_states_across_floors_and_difficulties(self):
        path = ROOT / 'evidence/ghidra/dungeon-scheduler-spawning-episode-1.json.gz'
        traces = json.loads(gzip.decompress(path.read_bytes()))['traces']
        covered = set()
        for floor_start in (0, 32, 64):
            for difficulty in range(4):
                for mode in (1, 2):
                    trace = traces[floor_start + difficulty * 4 + mode]
                    data = bytes.fromhex(trace['before']['data'])
                    floor = struct.unpack_from('<H', data, 0x96)[0]
                    actual_difficulty = struct.unpack_from('<H', data, 0x4c60)[0]
                    with self.subTest(floor=floor, difficulty=actual_difficulty, mode=mode):
                        self.assertEqual(actual_difficulty, difficulty)
                        native, _ = self.compare(dict(state=trace['before'],
                                                       input=dict(elapsed=trace['elapsed'], stop=False)))
                        self.assertGreater(len(native['randomDraws']), 0)
                        covered.add((floor, difficulty))
        self.assertEqual(covered, {(floor, difficulty) for floor in (3, 4, 5) for difficulty in range(4)})

    def test_dungeon_turn_continuations_keep_independent_driver_states(self):
        path = ROOT / 'evidence/ghidra/dungeon-scheduler-spawning-episode-1.json.gz'
        traces = json.loads(gzip.decompress(path.read_bytes()))['traces']
        covered = set()
        for index in (1, 37, 73):
            native_state = managed_state = traces[index]['before']
            floor = struct.unpack_from('<H', bytes.fromhex(native_state['data']), 0x96)[0]
            draws = 0
            for action in range(32):
                with self.subTest(floor=floor, action=action):
                    turn = dict(elapsed=25, stop=False)
                    native, managed = self.compare(dict(state=native_state, input=turn),
                                                   dict(state=managed_state, input=turn))
                    draws += len(native['randomDraws'])
                    native_state, managed_state = native['state'], managed['state']
                    self.assertNotEqual(bytes.fromhex(native_state['data'])[0x4eb6], 4,
                                        'Existing dungeon continuation ended in player death')
            self.assertGreater(draws, 0)
            covered.add(floor)
        self.assertEqual(covered, {3, 4, 5})

    def test_health_based_attacks_reach_timed_queue_allocation_during_turns(self):
        traces = json.loads(gzip.decompress((ROOT / 'evidence/ghidra/entity-health-routes-episode-1.json.gz').read_bytes()))['traces']
        allocated = resized = released = False
        observed_durations = set()
        descriptors, repeats = set(), set()
        for index, trace in enumerate(traces):
            descriptors.add(trace['descriptorIndex'])
            repeats.add(trace['repeats'])
            for health in (1, 2, 17, 255, 32767):
                with self.subTest(index=index, health=health):
                    state = dict(trace['before'])
                    state['records'] = dict(state['records'])
                    actor = str(trace['actor'])
                    raw = bytearray.fromhex(state['records'][actor])
                    struct.pack_into('<2H', raw, 2, health, health)
                    state['records'][actor] = raw.hex()
                    native, _ = self.compare(dict(state=state, input=dict(elapsed=50, stop=False)))
                    created = native['state']['nextHandle'] > trace['before']['nextHandle']
                    allocated |= created
                    queue = struct.unpack_from('<H', bytes.fromhex(native['state']['data']), 0x506)[0]
                    if queue != 0:
                        record = bytes.fromhex(native['state']['records'][str(queue)])
                        resized |= len(record) > 14
                        count, capacity = struct.unpack_from('<2H', record)
                        self.assertLessEqual(count, capacity)
                        entries = [struct.unpack_from('<5H', record, 4 + slot * 10) for slot in range(count)]
                        self.assertTrue(all(entry[1] == 0x20 for entry in entries))
                        self.assertTrue(all(entry[2] == 1 for entry in entries))
                        self.assertEqual([entry[0] for entry in entries], sorted(entry[0] for entry in entries))
                        observed_durations.update(entry[0] for entry in entries)
                    released |= created and queue == 0
        self.assertTrue(allocated, 'Timed queue allocation branch was not exercised')
        self.assertTrue(resized, 'Timed queue resize branch was not exercised')
        self.assertTrue(released, 'Timed queue release branch was not exercised')
        self.assertGreater(len(observed_durations), 1, 'Native poison durations did not vary')
        self.assertEqual(descriptors, {23, 24, 26, 27})
        self.assertEqual(repeats, {1, 2})

    def test_world_effect_expiry_during_scheduler_turn(self):
        trace = self.traces[0]
        for effect, delta in ((0x8c, 0), (0x8d, 0xffce), (0x8e, 0xffce)):
            for actor_index in (0, 1, 2):
              with self.subTest(effect=effect, actor_index=actor_index):
                  state = dict(trace['before'])
                  state['records'] = dict(state['records'])
                  data = bytearray.fromhex(state['data'])
                  registry = struct.unpack_from('<H', data, 0x4eba)[0]
                  actor = struct.unpack_from('<H', bytes.fromhex(state['records'][str(registry)]), 4 + actor_index * 2)[0]
                  raw = bytearray.fromhex(state['records'][str(actor)])
                  if effect == 0x8c:
                      raw[11] |= 2
                  before_actor = bytes(raw)
                  state['records'][str(actor)] = raw.hex()
                  data[0x4c57], data[0x4c58] = 4, 9
                  struct.pack_into('<5H', data, 0x4de0, 1, effect, actor, delta, 0)
                  state['data'] = data.hex()
                  native, _ = self.compare(dict(state=state, input=dict(elapsed=600, stop=False)))
                  after_data = bytes.fromhex(native['state']['data'])
                  self.assertEqual(struct.unpack_from('<H', after_data, 0x4de0)[0], 0)
                  after_actor = bytes.fromhex(native['state']['records'][str(actor)])
                  field = {0x8c: 11, 0x8d: 7, 0x8e: 6}[effect]
                  self.assertNotEqual(before_actor[field], after_actor[field])

    def test_world_effect_8f_queues_native_delayed_turn(self):
        for elapsed, delay in ((600, delay) for delay in (0, 1, 49, 50, 51, 599, 600, 601, 0x258, 0x4e20)):
            with self.subTest(elapsed=elapsed, delay=delay):
                state = dict(self.traces[0]['before'])
                data = bytearray.fromhex(state['data'])
                before_clock = struct.unpack_from('<I', data, 0x3cfa)[0]
                data[0x4c57], data[0x4c58] = 4, 9
                struct.pack_into('<5H', data, 0x4de0, 1, 0x8f, delay, 0x1234, 0xabcd)
                state['data'] = data.hex()
                native, _ = self.compare(dict(state=state, input=dict(elapsed=elapsed, stop=False)))
                after = bytes.fromhex(native['state']['data'])
                self.assertEqual(struct.unpack_from('<H', after, 0x4de0)[0], 0)
                self.assertEqual(struct.unpack_from('<2H', after, 0x32c), (0, 0))
                after_clock = struct.unpack_from('<I', after, 0x3cfa)[0]
                self.assertGreaterEqual((after_clock - before_clock) & 0xffffffff, elapsed + delay)
                self.assertIn('You fall asleep!', native['messages'])

    def test_world_effect_64_restores_health_with_native_word_arithmetic(self):
        for health, maximum, parameter, minimum in ((20000, 30000, 10, 0), (29995, 30000, 10, 1),
                (20000, 30000, 0xffff, 0), (10000, 30000, 0x1234, 0x4567),
                (30000, 30000, 0xffff, 1000)):
            with self.subTest(health=health, maximum=maximum, parameter=parameter, minimum=minimum):
                state = dict(self.traces[0]['before'])
                data = bytearray.fromhex(state['data'])
                data[0xb6] = 0  # Avoid the separate visible-window DOS-clock animation path.
                struct.pack_into('<HH', data, 0x4cfc, health, maximum)
                struct.pack_into('<5H', data, 0x4de0, 1, 0x64, parameter, minimum, 0x9876)
                state['data'] = data.hex()
                native, _ = self.compare(dict(state=state, input=dict(elapsed=600, stop=False)))
                self.assertIn('You feel healthier!', native['messages'])

    def test_world_effect_64_visible_animation_matches_native_clock_and_rng_batches(self):
        for samples, expected_batches in (((1000, 1100), 1), ((1000, 1099, 1100), 2),
                                          ((8639999, 0, 99), 2)):
            state = dict(self.traces[0]['before'])
            data = bytearray.fromhex(state['data'])
            data[0xb6], data[0x4eb6] = 1, 1
            struct.pack_into('<HH', data, 0x4cfc, 20000, 30000)
            struct.pack_into('<5H', data, 0x4de0, 1, 0x64, 10, 0, 0)
            state['data'] = data.hex()
            with self.subTest(samples=samples):
                native, _ = self.compare(dict(state=state, input=dict(elapsed=600, stop=False,
                    animationClockCentiseconds=list(samples))))
                baseline = dict(state=state, input=dict(elapsed=600, stop=False))
                baseline_data = bytearray.fromhex(state['data'])
                baseline_data[0xb6] = 0
                baseline['state'] = dict(state)
                baseline['state']['data'] = baseline_data.hex()
                without_animation = step(baseline)
                self.assertEqual(len(native['randomDraws']) - len(without_animation['randomDraws']), expected_batches * 300)
                self.assertEqual(native['nativeAnimationPixelCalls'], expected_batches * 100)
                self.assertEqual(native['nativeAnimationClockCalls'], expected_batches + 1)
                self.assertIn('You feel healthier!', native['messages'])

    def test_world_effect_73_restores_all_negative_modifier2_attributes(self):
        modifiers = ((0, 0, 0, 0), (-1, 0, 0, 0), (0, -5, 0, 0),
                     (0, 0, -127, 0), (0, 0, 0, -128), (-1, -5, -127, -128))
        for values in modifiers:
            for queued in (False, True):
                with self.subTest(modifiers=values, queued=queued):
                    state = dict(self.traces[0]['before'])
                    state['records'] = dict(state['records'])
                    data = bytearray.fromhex(state['data'])
                    data[0x4cf4:0x4cf8] = bytes(value & 0xff for value in values)
                    struct.pack_into('<HH', data, 0x4cfc, 1000, 1000)
                    if queued:
                        handle = state['nextHandle']
                        state['nextHandle'] += 2
                        struct.pack_into('<H', data, 0x4154, handle)
                        state['records'][str(handle)] = struct.pack('<HH5H', 1, 1, 1, 0x73, 0xffff, 0xabcd, 0x1234).hex()
                        struct.pack_into('<5H', data, 0x4de0, 0, 0, 0, 0, 0)
                    else:
                        struct.pack_into('<5H', data, 0x4de0, 1, 0x73, 0xffff, 0xabcd, 0x1234)
                    state['data'] = data.hex()
                    self.compare(dict(state=state, input=dict(elapsed=600, stop=False)))

    def test_world_effect_5f_reveals_traps_for_varied_arguments(self):
        for parameter, arg0, arg1 in ((0, 0, 0), (1, 0x4321, 0x8765), (0xffff, 0xabcd, 0xef01)):
            with self.subTest(parameter=parameter):
                state = dict(self.traces[0]['before'])
                data = bytearray.fromhex(state['data'])
                struct.pack_into('<5H', data, 0x4de0, 1, 0x5f, parameter, arg0, arg1)
                state['data'] = data.hex()
                native, _ = self.compare(dict(state=state, input=dict(elapsed=600, stop=False)))
                self.assertIn('you sense traps', ' '.join(native['messages']).lower())

    def test_world_effect_65_clears_resistance_slot_fourteen(self):
        for value, args in ((0, (0, 0, 0)), (1, (0xffff, 0x4321, 0x8765)),
                            (0x8000, (0x1234, 0xabcd, 0xef01)), (0xffff, (0x7fff, 0xffff, 0x8000))):
            with self.subTest(value=value):
                state = dict(self.traces[0]['before'])
                data = bytearray.fromhex(state['data'])
                struct.pack_into('<H', data, 0x4934, value)
                struct.pack_into('<5H', data, 0x4de0, 1, 0x65, *args)
                state['data'] = data.hex()
                native, _ = self.compare(dict(state=state, input=dict(elapsed=600, stop=False)))
                self.assertEqual(struct.unpack_from('<H', bytes.fromhex(native['state']['data']), 0x4934)[0], 0)

    def test_world_effect_68_learns_specific_or_first_available_spell(self):
        cases = [(parameter, False, False) for parameter in range(36)]
        cases.extend(((0, True, False), (0xffff, False, False), (10, False, True)))
        for parameter, known, full_slots in cases:
            with self.subTest(parameter=parameter, known=known, full_slots=full_slots):
                state = dict(self.traces[0]['before'])
                data = bytearray.fromhex(state['data'])
                source_cost = data[0x63a + parameter * 12 + 4] if parameter != 0xffff else 0xff
                if not full_slots:
                    struct.pack_into('<10h', data, 0x81c, *([-1] * 10))
                    struct.pack_into('<H', data, 0x81a, 0)
                else:
                    for index in range(10): struct.pack_into('<h', data, 0x81c + index * 2, index)
                    struct.pack_into('<H', data, 0x81a, 10)
                already_known = known or source_cost != 0xff
                if known:
                    data[0x63a + parameter * 12 + 4] = 2
                struct.pack_into('<5H', data, 0x4de0, 1, 0x68, parameter, 0x9876, 0xabcd)
                state['data'] = data.hex()
                native, _ = self.compare(dict(state=state, input=dict(elapsed=600, stop=False)))
                result = bytes.fromhex(native['state']['data'])
                selected = 0 if parameter == 0xffff else parameter
                if already_known:
                    self.assertIn('already know', ' '.join(native['messages']).lower())
                else:
                    self.assertNotEqual(result[0x63a + selected * 12 + 4], 0xff)
                    self.assertIn('You learn the spell of', ' '.join(native['messages']))
                expected_count = 10 if full_slots else (0 if already_known else 1)
                self.assertEqual(struct.unpack_from('<H', result, 0x81a)[0], expected_count)

        state = dict(self.traces[0]['before'])
        data = bytearray.fromhex(state['data'])
        for index in range(32): data[0x63a + index * 12 + 4] = 2
        struct.pack_into('<10h', data, 0x81c, *([-1] * 10))
        struct.pack_into('<H', data, 0x81a, 0)
        struct.pack_into('<5H', data, 0x4de0, 1, 0x68, 0xffff, 0x9876, 0xabcd)
        state['data'] = data.hex()
        native, _ = self.compare(dict(state=state, input=dict(elapsed=600, stop=False)))
        self.assertNotIn('You learn the spell of', ' '.join(native['messages']))

    def test_world_effect_67_awards_next_level_without_pending_spell_choice(self):
        for parameter, arg0, arg1 in ((0, 0, 0), (0xffff, 0x8000, 0xffff)):
            with self.subTest(parameter=parameter, arg0=arg0, arg1=arg1):
                state = dict(self.traces[0]['before'])
                data = bytearray.fromhex(state['data'])
                struct.pack_into('<H', data, 0x4d04, 1)
                struct.pack_into('<I', data, 0x4d06, 0)
                struct.pack_into('<I', data, 0x4d0a, 0)
                for index in range(32):
                    if index not in (21, 22): data[0x63a + index * 12 + 4] = 2
                data[0x4c57:0x4c59] = bytes((4, 9))
                struct.pack_into('<5H', data, 0x4de0, 1, 0x67, parameter, arg0, arg1)
                state['data'] = data.hex()
                native, _ = self.compare(dict(state=state, input=dict(elapsed=600, stop=False)))
                result = bytes.fromhex(native['state']['data'])
                self.assertEqual(struct.unpack_from('<H', result, 0x4d04)[0], 2)
                self.assertIn('Welcome to Level 2', ' '.join(native['messages']))

    def test_world_effect_67_scripted_spell_choice_resumes_native_and_managed_scheduler(self):
        state = dict(self.traces[0]['before'])
        data = bytearray.fromhex(state['data'])
        struct.pack_into('<H', data, 0x4d04, 1)
        struct.pack_into('<II', data, 0x4d06, 0, 0)
        struct.pack_into('<10h', data, 0x81c, *([-1] * 10))
        data[0x4c57:0x4c59] = bytes((4, 9))
        struct.pack_into('<5H', data, 0x4de0, 1, 0x67, 0, 0, 0)
        state['data'] = data.hex()
        native, managed = self.compare(dict(state=state, input=dict(elapsed=600, stop=False, spellChoices=[0])))
        self.assertEqual(native['nativeSpellChoices'], [0])
        self.assertEqual(struct.unpack_from('<H', bytes.fromhex(managed['state']['data']), 0x4d04)[0], 2)
        self.assertIn('You learn the spell of', ' '.join(native['messages']))
        self.assertIn('Welcome to Level 2', ' '.join(native['messages']))

    def test_world_effect_72_restores_mana_with_native_signed_word_arithmetic(self):
        cases = ((100, 30000, 1, 0), (100, 30000, 10, 0), (29990, 30000, 100, 0), (10000, 30000, 0xffff, 0),
                 (0xffff, 4000, 100, 0), (1000, 5000, 0xffff, 0x8000),
                 (1000, 30000, 0, 0x7fff), (50, 0xffff, 100, 0))
        for mana, maximum, parameter, minimum in cases:
            with self.subTest(mana=mana, maximum=maximum, parameter=parameter, minimum=minimum):
                state = dict(self.traces[0]['before'])
                data = bytearray.fromhex(state['data'])
                data[0xb6] = 0
                struct.pack_into('<HH', data, 0x4d00, mana, maximum)
                struct.pack_into('<5H', data, 0x4de0, 1, 0x72, parameter, minimum, 0x9876)
                state['data'] = data.hex()
                self.compare(dict(state=state, input=dict(elapsed=600, stop=False)))

    def test_world_effect_72_visible_animation_matches_native_clock_and_rng(self):
        state = dict(self.traces[0]['before'])
        data = bytearray.fromhex(state['data'])
        data[0xb6], data[0x4eb6] = 1, 1
        struct.pack_into('<HH', data, 0x4d00, 1000, 30000)
        struct.pack_into('<5H', data, 0x4de0, 1, 0x72, 100, 40, 0)
        state['data'] = data.hex()
        native, _ = self.compare(dict(state=state, input=dict(elapsed=600, stop=False,
            animationClockCentiseconds=[8639999, 0, 99])))
        self.assertEqual(len(native['randomDraws']), 648)
        self.assertEqual(native['nativeAnimationPixelCalls'], 200)
        self.assertEqual(native['nativeAnimationClockCalls'], 3)
        self.assertIn('You feel full of mystic power!', native['messages'])

    def test_world_effects_6e_through_71_restore_negative_attribute_modifiers(self):
        for effect_type in range(0x6e, 0x72):
            attribute = effect_type - 0x6e
            for modifier4, modifier2 in ((0, 0), (-1, 0), (0, -5), (-128, -128), (127, -1), (-1, 127)):
                with self.subTest(effect_type=effect_type, modifier4=modifier4, modifier2=modifier2):
                    state = dict(self.traces[0]['before'])
                    data = bytearray.fromhex(state['data'])
                    data[0x4cf0 + attribute] = modifier4 & 0xff
                    data[0x4cf4 + attribute] = modifier2 & 0xff
                    struct.pack_into('<5H', data, 0x4de0, 1, effect_type, 0xffff, 0x4321, 0x8765)
                    state['data'] = data.hex()
                    native, _ = self.compare(dict(state=state, input=dict(elapsed=600, stop=False)))
                    after = bytes.fromhex(native['state']['data'])
                    self.assertEqual(after[0x4cf0 + attribute], max(0, modifier4))
                    self.assertEqual(after[0x4cf4 + attribute], max(0, modifier2))

    def test_world_attribute_recovery_keeps_same_tick_health_callback_order(self):
        for current_type, pending_type in ((0x20, 0x73), (0x73, 0x20)):
            with self.subTest(current=current_type, pending=pending_type):
                state = dict(self.traces[0]['before'])
                state['records'] = dict(state['records'])
                data = bytearray.fromhex(state['data'])
                data[0x4cf4:0x4cf8] = bytes((0, 0, 0, 0xf6))
                struct.pack_into('<HH', data, 0x4cfc, 1000, 1000)
                struct.pack_into('<5H', data, 0x4de0, 1, current_type, 5, 0, 0)
                handle = state['nextHandle']
                state['nextHandle'] += 2
                struct.pack_into('<H', data, 0x4154, handle)
                state['records'][str(handle)] = struct.pack('<HH5H', 1, 1, 1, pending_type, 5, 0xabcd, 0x1234).hex()
                state['data'] = data.hex()
                self.compare(dict(state=state, input=dict(elapsed=600, stop=False)))

    def test_world_poison_expiry_matches_native_with_scheduler_health_sync(self):
        for health, damage, resistance in ((1, 1, 0), (2, 7, 0), (1200, 99, 0),
                                           (1, 99, 1), (1, 99, -1)):
            with self.subTest(health=health, damage=damage, resistance=resistance):
                state = dict(self.traces[0]['before'])
                data = bytearray.fromhex(state['data'])
                data[0x4c57], data[0x4c58] = 4, 9
                struct.pack_into('<hh', data, 0x4cfc, health, health)
                for slot in range(11):
                    struct.pack_into('<h', data, 0x4918 + slot * 2, resistance)
                struct.pack_into('<5H', data, 0x4de0, 1, 0x20, damage, 0, 0)
                state['data'] = data.hex()
                self.compare(dict(state=state, input=dict(elapsed=600, stop=False)))

    def test_world_poison_expiry_precedes_slow_queue_and_follows_fast_queue(self):
        state = dict(self.traces[0]['before'])
        state['records'] = dict(state['records'])
        data = bytearray.fromhex(state['data'])
        data[0x4c57], data[0x4c58] = 4, 9
        struct.pack_into('<hh', data, 0x4cfc, 1200, 1200)
        for slot in range(11):
            struct.pack_into('<h', data, 0x4918 + slot * 2, 0)
        for pointer, duration, amount in ((0x506, 12, 3), (0x504, 1, 7), (0x4154, 1, 99)):
            handle = state['nextHandle']
            state['nextHandle'] += 2
            struct.pack_into('<H', data, pointer, handle)
            state['records'][str(handle)] = struct.pack('<HH5H', 1, 1, duration, 0x20, amount, 0, 0).hex()
        struct.pack_into('<5H', data, 0x4de0, 1, 0x20, 5, 0, 0)
        state['data'] = data.hex()
        self.compare(dict(state=state, input=dict(elapsed=600, stop=False)))

    def test_creature_cleanup_queue_positions_match_native(self):
        for actors in ((0x5678,), (0x5678, 0x1234), (0x1234, 0x5678),
                       (0x1234, 0x5678, 0x1234), (0x5678, 0x5678, 0x1234)):
            with self.subTest(actors=actors):
                state = dict(self.traces[0]['before'])
                state['records'] = dict(state['records'])
                data = bytearray.fromhex(state['data'])
                handle = state['nextHandle']
                state['nextHandle'] += 2
                struct.pack_into('<H', data, 0x4154, handle)
                struct.pack_into('<H', data, 0x4de0, 0)
                state['data'] = data.hex()
                queue = struct.pack('<HH', len(actors), len(actors))
                queue += b''.join(struct.pack('<5H', index + 1, 0x8c, actor, 0, 0)
                                  for index, actor in enumerate(actors))
                state['records'][str(handle)] = queue.hex()
                native, _ = self.compare(dict(operation='creature-effect-cleanup', state=state,
                                              input=dict(actor=0x5678)))
                if actors[-1] == 0x5678:
                    self.assertNotIn(str(handle), native['state']['records'])

    def test_creature_cleanup_type90_refuses_atomically(self):
        state = dict(self.traces[0]['before'])
        state['records'] = dict(state['records'])
        handle = state['nextHandle']
        state['nextHandle'] += 2
        data = bytearray.fromhex(state['data'])
        registry = struct.unpack_from('<H', data, 0x4eba)[0]
        actor = struct.unpack_from('<H', bytes.fromhex(state['records'][str(registry)]), 4)[0]
        struct.pack_into('<H', data, 0x4154, handle)
        data[0x4de0:0x4dea] = struct.pack('<5H', 1, 0x90, actor, 17, 23)
        queue = struct.pack('<HH5H', 1, 1, 1, 0x90, actor, 17, 23)
        state['records'][str(handle)] = queue.hex()
        state['data'] = data.hex()
        result = self.managed_step(dict(operation='creature-effect-cleanup', state=state,
                                         input=dict(actor=actor)))
        self.assertEqual(result['unsupported'], 'Native kill cleanup stalls on a queued type 0x90 effect for this creature.')
        self.assertEqual(result['state']['data'], state['data'])
        self.assertEqual(result['state']['records'], state['records'])
        self.assertEqual(result['state']['nextHandle'], state['nextHandle'])
        self.assertEqual(result['randomDraws'], [])

    def test_creature_world_effect_varied_arguments_match_native(self):
        initial = self.traces[0]['before']
        data = bytes.fromhex(initial['data'])
        registry = struct.unpack_from('<H', data, 0x4eba)[0]
        actor = struct.unpack_from('<H', bytes.fromhex(initial['records'][str(registry)]), 4)[0]
        messages = set()
        for effect in (0x8c, 0x8d, 0x8e):
            for delta in (0, 1, 0xff, 0x100, 0x7fff, 0x8000, 0xffff):
                for target in (actor, 0):
                    with self.subTest(effect=effect, delta=delta, target=target):
                        state = dict(initial)
                        data = bytearray.fromhex(state['data'])
                        data[0x4c57], data[0x4c58] = 4, 9
                        struct.pack_into('<5H', data, 0x4de0, 1, effect, target, delta, 0x4321)
                        state['data'] = data.hex()
                        native, _ = self.compare(dict(state=state, input=dict(elapsed=600, stop=False)))
                        messages.update(native['messages'])
        self.assertGreaterEqual(len(messages), 3, 'Visible native callback messages were not exercised')

    def test_overlapping_creature_effects_expire_in_native_order(self):
        initial = self.traces[0]['before']
        data = bytes.fromhex(initial['data'])
        registry = struct.unpack_from('<H', data, 0x4eba)[0]
        actor = struct.unpack_from('<H', bytes.fromhex(initial['records'][str(registry)]), 4)[0]
        expiry_states = []
        for elapsed in (600, 1200, 1800, 3000):
            with self.subTest(elapsed=elapsed):
                state = dict(initial)
                state['records'] = dict(state['records'])
                raw = bytearray.fromhex(state['records'][str(actor)])
                raw[11] |= 2
                state['records'][str(actor)] = raw.hex()
                data = bytearray.fromhex(state['data'])
                data[0x4c57], data[0x4c58] = 4, 9
                struct.pack_into('<5H', data, 0x4de0, 1, 0x8c, actor, 0, 0)
                handle = state['nextHandle']
                state['nextHandle'] += 2
                struct.pack_into('<H', data, 0x4154, handle)
                queue = struct.pack('<HH', 3, 3)
                queue += b''.join(struct.pack('<5H', delay, effect, actor, delta, 0)
                                  for delay, effect, delta in ((1, 0x8d, 1), (1, 0x8e, 0xffff), (2, 0x8d, 0xffce)))
                state['records'][str(handle)] = queue.hex()
                state['data'] = data.hex()
                native, _ = self.compare(dict(state=state, input=dict(elapsed=elapsed, stop=False)))
                after = bytes.fromhex(native['state']['data'])
                expiry_states.append((struct.unpack_from('<H', after, 0x4de2)[0],
                                      struct.unpack_from('<H', after, 0x4154)[0] != 0))
        self.assertEqual(expiry_states, [(0x8d, True), (0x8e, True), (0x8d, False), (0x8d, False)])

    def test_type32_damage_matches_native_health_resistance_and_queue_limits(self):
        for pointer, elapsed in ((0x506, 5), (0x504, 600)):
            for health, damage, resistance in ((1, 1, 0), (2, 7, 0), (32767, 65535, 0),
                                               (-1, 3, 0), (1, 99, 1), (1, 99, -1)):
                with self.subTest(pointer=pointer, health=health, damage=damage, resistance=resistance):
                    state = dict(self.traces[0]['before'])
                    state['records'] = dict(state['records'])
                    data = bytearray.fromhex(state['data'])
                    handle = state['nextHandle']
                    state['nextHandle'] += 2
                    struct.pack_into('<H', data, pointer, handle)
                    struct.pack_into('<h', data, 0x4cfc, health)
                    # All resistance slots receive the same value; native class-5 lookup selects one slot.
                    for offset in range(0x4918, 0x492e, 2):
                        struct.pack_into('<h', data, offset, resistance)
                    state['records'][str(handle)] = struct.pack('<HH5H', 1, 1, 1, 0x20,
                                                               damage, 0, 0).hex()
                    state['data'] = data.hex()
                    self.compare(dict(state=state, input=dict(elapsed=elapsed, stop=False)))

    def test_level20_kind13_trap_queue_ticks_through_the_scheduler(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-trap-poison-scheduler-held-out-reservation.json').read_text())
        case = reservation['cases'][0]
        fixture = json.loads(gzip.decompress((ROOT / case['sourceEvidence']).read_bytes()))
        trace = fixture['cases'][case['sourceCaseIndex']]
        state = dict(trace['after'])
        state['records'] = dict(trace['after']['records'])
        data = bytearray.fromhex(state['data'])
        now = struct.unpack_from('<I', data, 0x3cfa)[0]
        registry = struct.unpack_from('<H', data, 0x4eba)[0]
        if registry:
            records = state['records']
            creature_list = bytes.fromhex(records[str(registry)])
            for index in range(struct.unpack_from('<H', creature_list)[0]):
                actor_handle = struct.unpack_from('<H', creature_list, 4 + index * 2)[0]
                actor = bytearray.fromhex(records[str(actor_handle)])
                struct.pack_into('<I', actor, 14, (now + case['elapsed'] + 1) & 0xffffffff)
                records[str(actor_handle)] = actor.hex()
        state['data'] = data.hex()
        native, _ = self.compare(dict(state=state, input=dict(elapsed=case['elapsed'], stop=False)))
        after = bytes.fromhex(native['state']['data'])
        queue_handle = struct.unpack_from('<H', after, 0x504)[0]
        queue = bytes.fromhex(native['state']['records'][str(queue_handle)])
        self.assertEqual(struct.unpack_from('<HH', queue), (1, 1))
        self.assertEqual(struct.unpack_from('<5H', queue, 4), (23, 32, 1, 0, 0))
        self.assertEqual(struct.unpack_from('<h', after, 0x4cfc)[0], 99)
        print('PASS held-out level20 kind13 trap-to-scheduler continuation: native and managed slow poison tick match.')

    def test_creature_melee_poison_queue_ticks_through_the_scheduler(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-melee-poison-scheduler-held-out-reservation.json').read_text())
        case = reservation['case']
        fixture = json.loads(gzip.decompress((ROOT / case['sourceEvidence']).read_bytes()))
        trace = fixture['traces'][case['traceIndex']]
        state = dict(trace['before'])
        state['records'] = dict(state['records'])
        data = bytearray.fromhex(state['data'])
        for slot in range(11): struct.pack_into('<h', data, 0x4918 + slot * 2, 0)
        state['data'] = data.hex()
        registry = struct.unpack_from('<H', data, 0x4eba)[0]
        actor = struct.unpack_from('<H', bytes.fromhex(state['records'][str(registry)]), 4)[0]
        attack, _ = self.compare(dict(operation='creature-melee', state=state,
            input=dict(actor=actor, descriptor=case['descriptor'], charge=False)))
        attacked = bytes.fromhex(attack['state']['data'])
        queue_handle = struct.unpack_from('<H', attacked, 0x504)[0]
        self.assertNotEqual(queue_handle, 0)
        queue = bytes.fromhex(attack['state']['records'][str(queue_handle)])
        self.assertEqual(struct.unpack_from('<HH', queue), (1, 1))
        self.assertEqual(struct.unpack_from('<5H', queue, 4), (1, 32, 1, 0, 0))
        before_health = struct.unpack_from('<h', attacked, 0x4cfc)[0]
        tick_state = dict(attack['state'])
        tick_state['records'] = dict(tick_state['records'])
        now = struct.unpack_from('<I', attacked, 0x3cfa)[0]
        registry = struct.unpack_from('<H', attacked, 0x4eba)[0]
        if registry:
            creature_list = bytes.fromhex(tick_state['records'][str(registry)])
            for index in range(struct.unpack_from('<H', creature_list)[0]):
                actor_handle = struct.unpack_from('<H', creature_list, 4 + index * 2)[0]
                actor = bytearray.fromhex(tick_state['records'][str(actor_handle)])
                struct.pack_into('<I', actor, 14, (now + case['schedulerElapsed'] + 1) & 0xffffffff)
                tick_state['records'][str(actor_handle)] = actor.hex()
        tick, _ = self.compare(dict(state=tick_state, input=dict(elapsed=case['schedulerElapsed'], stop=False)))
        after = bytes.fromhex(tick['state']['data'])
        self.assertEqual(struct.unpack_from('<h', after, 0x4cfc)[0], before_health)
        self.assertEqual(struct.unpack_from('<H', after, 0x504)[0], 0)
        print('PASS held-out creature melee-to-scheduler continuation: native and managed type32 queue tick match.')

    def test_timed_type90_is_native_noop(self):
        for pointer, elapsed in ((0x506, 5), (0x504, 600)):
            state = dict(self.traces[0]['before'])
            state['records'] = dict(state['records'])
            data = bytearray.fromhex(state['data'])
            handle = state['nextHandle']
            state['nextHandle'] += 2
            struct.pack_into('<H', data, pointer, handle)
            struct.pack_into('<h', data, 0x4cfc, 17)
            state['records'][str(handle)] = struct.pack('<HH5H', 1, 1, 1, 0x90, 0xffff, 0x4321, 0x8765).hex()
            state['data'] = data.hex()
            native, _ = self.compare(dict(state=state, input=dict(elapsed=elapsed, stop=False)))

    def test_reserved_timed_damage_queues_match_native(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-timed-queue-held-out-reservation.json').read_text())
        self.assertEqual(reservation['status'], 'validated')
        draws = 0
        for case in reservation['cases']:
            with self.subTest(case=case['id']):
                source = self.traces[case['traceIndex']]['before']
                state = dict(source); state['records'] = dict(source['records'])
                data = bytearray.fromhex(state['data'])
                struct.pack_into('<I', data, 0x4eb2, case['seed'])
                struct.pack_into('<H', data, 0xa4, case['difficulty'])
                struct.pack_into('<h', data, 0x4cfc, case['health'])
                if 'maximumHealth' in case:
                    struct.pack_into('<h', data, 0x4cfe, case['maximumHealth'])
                for index in range(11):
                    struct.pack_into('<h', data, 0x4918 + index * 2, case['resistance'])
                now = struct.unpack_from('<I', data, 0x3cfa)[0]
                registry = struct.unpack_from('<H', data, 0x4eba)[0]
                if registry:
                    actors = bytes.fromhex(state['records'][str(registry)])
                    for index in range(struct.unpack_from('<H', actors)[0]):
                        handle = struct.unpack_from('<H', actors, 4 + index * 2)[0]
                        actor = bytearray.fromhex(state['records'][str(handle)])
                        struct.pack_into('<I', actor, 14, (now + case['elapsed'] + 1) & 0xffffffff)
                        state['records'][str(handle)] = actor.hex()
                next_handle = state['nextHandle']
                queue_handles = set()
                for pointer, name in ((0x506, 'fast'), (0x504, 'slow')):
                    effects = case[name]
                    if not effects:
                        struct.pack_into('<H', data, pointer, 0)
                        continue
                    handle = next_handle; next_handle += 2
                    queue_handles.add(str(handle))
                    struct.pack_into('<H', data, pointer, handle)
                    state['records'][str(handle)] = (struct.pack('<HH', len(effects), len(effects)) +
                        b''.join(struct.pack('<5H', *(value & 0xffff for value in effect)) for effect in effects)).hex()
                state['nextHandle'] = next_handle
                state['data'] = data.hex()
                native, _ = self.compare(dict(state=state, input=dict(elapsed=case['elapsed'], stop=False)),
                                         allowed_timed_tail_records=queue_handles)
                draws += len(native['randomDraws'])
        self.assertEqual(len(reservation['cases']), 12)
        self.assertEqual(draws, reservation['validation']['orderedRandomDraws'])
        print(f"PASS held-out timed queues: {len(reservation['cases'])} cases, {draws} ordered scheduler RNG draws.")

    def test_player_expiry_type38_adds_parameter_with_word_wrapping(self):
        for initial, parameter, arg0, arg1, elapsed in (
            (0, 0, 0, 0, 600), (1, 1, 0, 0, 600),
            (0x7fff, 1, 0x4321, 0x8765, 600),
            (0xfffe, 3, 0x1234, 0x5678, 600),
            (0xffff, 0x8000, 0xabcd, 0xef01, 600),
            (0x1000, 0x7fff, 0xffff, 1, 1200)):
            with self.subTest(initial=initial, parameter=parameter, arg0=arg0, arg1=arg1, elapsed=elapsed):
                state = dict(self.traces[0]['before'])
                data = bytearray.fromhex(state['data'])
                struct.pack_into('<H', data, 0x4d0e, initial)
                struct.pack_into('<5H', data, 0x4e1e, 1, 0x38, parameter, arg0, arg1)
                state['data'] = data.hex()
                native, managed = self.compare(dict(state=state, input=dict(elapsed=elapsed, stop=False)))
                actual = struct.unpack_from('<H', bytes.fromhex(native['state']['data']), 0x4d0e)[0]
                self.assertEqual(actual, (initial + parameter) & 0xffff)
                self.assertIsNone(managed['unsupported'])

    def test_player_expiry_type13_loads_attack_damage_descriptor_from_record(self):
        for sides, count, bonus, elapsed in ((0x1234, 0xabcd, 0x9876, 600),
                                             (0, 0, 0xffff, 1200),
                                             (0xffff, 0x7fff, 0x8000, 1800)):
            with self.subTest(sides=sides, count=count, bonus=bonus, elapsed=elapsed):
                state = dict(self.traces[0]['before'])
                data = bytearray.fromhex(state['data'])
                struct.pack_into('<HHH', data, 0x90, 2, 1, 0)
                struct.pack_into('<5H', data, 0x4e1e, 1, 13, bonus, count, sides)
                state['data'] = data.hex()
                native, managed = self.compare(dict(state=state, input=dict(elapsed=elapsed, stop=False)))
                self.assertEqual(native['nativeEffectDispatches'], [13])
                actual = struct.unpack_from('<HHH', bytes.fromhex(native['state']['data']), 0x90)
                self.assertEqual(actual, (sides, count, bonus))
                self.assertIsNone(managed['unsupported'])

    def test_player_expiry_type13_pending_record_loads_attack_damage_descriptor(self):
        state = dict(self.traces[0]['before'])
        state['records'] = dict(state['records'])
        data = bytearray.fromhex(state['data'])
        handle = state['nextHandle']
        state['nextHandle'] += 2
        struct.pack_into('<H', data, 0x4ce6, handle)
        struct.pack_into('<5H', data, 0x4e1e, 1, 71, 0xffff, 0, 0)
        state['records'][str(handle)] = struct.pack('<HH5H', 1, 1, 0, 13, 0x9876, 0xabcd, 0x1234).hex()
        struct.pack_into('<HHH', data, 0x90, 2, 1, 0)
        state['data'] = data.hex()
        native, managed = self.compare(dict(state=state, input=dict(elapsed=1200, stop=False)))
        self.assertIn(13, native['nativeEffectDispatches'])
        self.assertEqual(struct.unpack_from('<HHH', bytes.fromhex(native['state']['data']), 0x90),
                         (0x1234, 0xabcd, 0x9876))
        self.assertIsNone(managed['unsupported'])

    def test_player_expiry_type14_appends_combat_bonus_record(self):
        for count, trait_mask, hit_bonus, damage_bonus in (
            (0, 0x0001, 2, 3), (1, 0x8000, 0xffff, 0x7fff), (3, 0xffff, 0x8000, 0x1234)):
            with self.subTest(count=count, trait_mask=trait_mask, hit_bonus=hit_bonus, damage_bonus=damage_bonus):
                state = dict(self.traces[0]['before'])
                data = bytearray.fromhex(state['data'])
                struct.pack_into('<H', data, 0x4d26, count)
                struct.pack_into('<5H', data, 0x4e1e, 1, 14, damage_bonus, trait_mask, hit_bonus)
                state['data'] = data.hex()
                native, managed = self.compare(dict(state=state, input=dict(elapsed=600, stop=False)))
                self.assertEqual(native['nativeEffectDispatches'], [14])
                after = bytes.fromhex(native['state']['data'])
                self.assertEqual(struct.unpack_from('<H', after, 0x4d26)[0], count + 1)
                self.assertEqual(struct.unpack_from('<HHH', after, 0x4d70 + count * 6),
                                 (damage_bonus, trait_mask, hit_bonus))
                self.assertIsNone(managed['unsupported'])

    def test_player_expiry_type14_pending_record_appends_combat_bonus(self):
        state = dict(self.traces[0]['before'])
        state['records'] = dict(state['records'])
        data = bytearray.fromhex(state['data'])
        handle = state['nextHandle']
        state['nextHandle'] += 2
        struct.pack_into('<H', data, 0x4ce6, handle)
        struct.pack_into('<5H', data, 0x4e1e, 1, 71, 0xffff, 0, 0)
        state['records'][str(handle)] = struct.pack('<HH5H', 1, 1, 0, 14, 0x4321, 0x8765, 0x1234).hex()
        struct.pack_into('<H', data, 0x4d26, 0)
        state['data'] = data.hex()
        native, managed = self.compare(dict(state=state, input=dict(elapsed=1200, stop=False)))
        self.assertIn(14, native['nativeEffectDispatches'])
        after = bytes.fromhex(native['state']['data'])
        self.assertEqual(struct.unpack_from('<H', after, 0x4d26)[0], 1)
        self.assertEqual(struct.unpack_from('<HHH', after, 0x4d70), (0x4321, 0x8765, 0x1234))
        self.assertIsNone(managed['unsupported'])

    def test_player_expiry_type25_appends_three_native_combat_bonuses(self):
        bonuses = ((0x0100, 0x0202, 0), (2, 0x0303, 0), (0x0020, 0x0404, 0))
        for initial_count in (0, 1):
            with self.subTest(initial_count=initial_count):
                state = dict(self.traces[0]['before'])
                data = bytearray.fromhex(state['data'])
                struct.pack_into('<H', data, 0x4d26, initial_count)
                if initial_count:
                    struct.pack_into('<HHH', data, 0x4d70, 0x5555, 0x6666, 0x7777)
                struct.pack_into('<5H', data, 0x4e1e, 1, 25, 0x9876, 0x1234, 0xabcd)
                state['data'] = data.hex()
                native, managed = self.compare(dict(state=state, input=dict(elapsed=600, stop=False)))
                self.assertEqual(native['nativeEffectDispatches'], [25])
                after = bytes.fromhex(native['state']['data'])
                self.assertEqual(struct.unpack_from('<H', after, 0x4d26)[0], initial_count + 3)
                if initial_count:
                    self.assertEqual(struct.unpack_from('<HHH', after, 0x4d70), (0x5555, 0x6666, 0x7777))
                for index, expected in enumerate(bonuses):
                    self.assertEqual(struct.unpack_from('<HHH', after, 0x4d70 + (initial_count + index) * 6), expected)
                self.assertIsNone(managed['unsupported'])

    def test_player_expiry_type25_pending_record_appends_three_native_combat_bonuses(self):
        state = dict(self.traces[0]['before'])
        state['records'] = dict(state['records'])
        data = bytearray.fromhex(state['data'])
        handle = state['nextHandle']
        state['nextHandle'] += 2
        struct.pack_into('<H', data, 0x4ce6, handle)
        struct.pack_into('<5H', data, 0x4e1e, 1, 71, 0xffff, 0, 0)
        state['records'][str(handle)] = struct.pack('<HH5H', 1, 1, 0, 25, 0xffff, 0x4321, 0x8765).hex()
        state['data'] = data.hex()
        native, managed = self.compare(dict(state=state, input=dict(elapsed=1200, stop=False)))
        self.assertIn(25, native['nativeEffectDispatches'])
        after = bytes.fromhex(native['state']['data'])
        self.assertEqual(struct.unpack_from('<H', after, 0x4d26)[0], 3)
        self.assertEqual([struct.unpack_from('<HHH', after, 0x4d70 + index * 6) for index in range(3)],
                         [(0x0100, 0x0202, 0), (2, 0x0303, 0), (0x0020, 0x0404, 0)])
        self.assertIsNone(managed['unsupported'])

    def test_player_expiry_type26_appends_native_combat_bonus(self):
        for initial_count in (0, 1):
            with self.subTest(initial_count=initial_count):
                state = dict(self.traces[0]['before'])
                data = bytearray.fromhex(state['data'])
                struct.pack_into('<H', data, 0x4d26, initial_count)
                if initial_count:
                    struct.pack_into('<HHH', data, 0x4d70, 0x5555, 0x6666, 0x7777)
                struct.pack_into('<5H', data, 0x4e1e, 1, 26, 0x9876, 0x1234, 0xabcd)
                state['data'] = data.hex()
                native, managed = self.compare(dict(state=state, input=dict(elapsed=600, stop=False)))
                self.assertEqual(native['nativeEffectDispatches'], [26])
                after = bytes.fromhex(native['state']['data'])
                self.assertEqual(struct.unpack_from('<H', after, 0x4d26)[0], initial_count + 1)
                self.assertEqual(struct.unpack_from('<HHH', after, 0x4d70 + initial_count * 6), (4, 0x0303, 0))
                if initial_count:
                    self.assertEqual(struct.unpack_from('<HHH', after, 0x4d70), (0x5555, 0x6666, 0x7777))
                self.assertIsNone(managed['unsupported'])

    def test_player_expiry_type26_pending_record_appends_native_combat_bonus(self):
        state = dict(self.traces[0]['before'])
        state['records'] = dict(state['records'])
        data = bytearray.fromhex(state['data'])
        handle = state['nextHandle']
        state['nextHandle'] += 2
        struct.pack_into('<H', data, 0x4ce6, handle)
        struct.pack_into('<5H', data, 0x4e1e, 1, 71, 0xffff, 0, 0)
        state['records'][str(handle)] = struct.pack('<HH5H', 1, 1, 0, 26, 0xffff, 0x4321, 0x8765).hex()
        state['data'] = data.hex()
        native, managed = self.compare(dict(state=state, input=dict(elapsed=1200, stop=False)))
        self.assertIn(26, native['nativeEffectDispatches'])
        after = bytes.fromhex(native['state']['data'])
        self.assertEqual(struct.unpack_from('<H', after, 0x4d26)[0], 1)
        self.assertEqual(struct.unpack_from('<HHH', after, 0x4d70), (4, 0x0303, 0))
        self.assertIsNone(managed['unsupported'])

    def test_player_expiry_type38_pending_record(self):
        state = dict(self.traces[0]['before'])
        state['records'] = dict(state['records'])
        data = bytearray.fromhex(state['data'])
        handle, parameter = state['nextHandle'], 0x8001
        state['nextHandle'] += 2
        struct.pack_into('<H', data, 0x4ce6, handle)
        struct.pack_into('<5H', data, 0x4e1e, 1, 71, 0xffff, 0, 0)
        state['records'][str(handle)] = struct.pack('<HH5H', 1, 1, 0, 0x38, parameter, 0x4321, 0x8765).hex()
        struct.pack_into('<H', data, 0x4d0e, 0xfffe)
        state['data'] = data.hex()
        native, managed = self.compare(dict(state=state, input=dict(elapsed=600, stop=False)))
        self.assertIsNone(managed['unsupported'])
        actual = struct.unpack_from('<H', bytes.fromhex(native['state']['data']), 0x4d0e)[0]
        self.assertEqual(actual, (0xfffe + parameter) & 0xffff)

    def test_player_expiry_speed_callbacks_use_parameter(self):
        for effect_type, offset, parameter in (
            (60, 0x4d14, 0), (60, 0x4d14, 1), (60, 0x4d14, 0x7fff),
            (60, 0x4d14, 0x8000), (60, 0x4d14, 0xffff),
            (64, 0x4d16, 0), (64, 0x4d16, 1), (64, 0x4d16, 0x7fff),
            (64, 0x4d16, 0x8000), (64, 0x4d16, 0xffff)):
            with self.subTest(effect_type=effect_type, parameter=parameter):
                state = dict(self.traces[0]['before'])
                data = bytearray.fromhex(state['data'])
                initial = 0x7ffe
                struct.pack_into('<H', data, offset, initial)
                struct.pack_into('<5H', data, 0x4e1e, 1, effect_type, parameter, 0x4321, 0x8765)
                state['data'] = data.hex()
                native, managed = self.compare(dict(state=state, input=dict(elapsed=600, stop=False)))
                actual = struct.unpack_from('<H', bytes.fromhex(native['state']['data']), offset)[0]
                delta = parameter if parameter < 0x8000 else parameter - 0x10000
                self.assertEqual(actual, (initial + delta) & 0xffff)
                self.assertIsNone(managed['unsupported'])

    def test_player_expiry_resistance_callbacks_use_parameter(self):
        indexes = {**{effect_type: effect_type - 35 for effect_type in range(35, 40)},
                   61: 16, 62: 11, 63: 19, 70: 15, 71: 18, 72: 17, 73: 20, 93: 21}
        for effect_type, index in indexes.items():
            for parameter in (0, 1, 0x8000, 0xffff):
                with self.subTest(effect_type=effect_type, parameter=parameter):
                    state = dict(self.traces[0]['before'])
                    data = bytearray.fromhex(state['data'])
                    offset = 0x4918 + index * 2
                    initial = -1 if parameter in (0, 0x8000) else 0x7fff
                    struct.pack_into('<h', data, offset, initial)
                    struct.pack_into('<5H', data, 0x4e1e, 1, effect_type, parameter, 0x4321, 0x8765)
                    state['data'] = data.hex()
                    native, managed = self.compare(dict(state=state, input=dict(elapsed=600, stop=False)))
                    actual = struct.unpack_from('<h', bytes.fromhex(native['state']['data']), offset)[0]
                    delta = parameter if parameter < 0x8000 else parameter - 0x10000
                    self.assertEqual(actual, ((initial + delta + 0x8000) & 0xffff) - 0x8000)
                    self.assertIsNone(managed['unsupported'])
                    if effect_type == 93 and parameter == 1:
                        self.assertEqual(native['nativeDrawingCalls'], 1)

    def test_player_expiry_type95_reveals_traps_and_matches_rng(self):
        for parameter, arg0, arg1 in ((0, 0, 0), (1, 0x4321, 0x8765), (0xffff, 0xabcd, 0xef01)):
            with self.subTest(parameter=parameter, arg0=arg0, arg1=arg1):
                state = dict(self.traces[0]['before'])
                data = bytearray.fromhex(state['data'])
                struct.pack_into('<5H', data, 0x4e1e, 1, 95, parameter, arg0, arg1)
                state['data'] = data.hex()
                native, _ = self.compare(dict(state=state, input=dict(elapsed=600, stop=False)))
                self.assertIn('you sense traps', ' '.join(native['messages']).lower())

    def test_player_expiry_type3a_reveals_native_region(self):
        for x, y, parameter in ((1, 1, 1), (1, 14, 1), (31, 1, 1), (31, 14, 1),
                                (1, 1, 0), (31, 14, 0xffff)):
            with self.subTest(x=x, y=y, parameter=parameter):
                state = dict(self.traces[0]['before'])
                data = bytearray.fromhex(state['data'])
                height, width = struct.unpack_from('<HH', data, 0x480)
                x, y = min(x, width - 1), min(y, height - 1)
                data[0x4d1c], data[0x4d1d] = x, y
                struct.pack_into('<5H', data, 0x4e1e, 1, 0x3a, parameter, 0x4321, 0x8765)
                state['data'] = data.hex()
                native, _ = self.compare(dict(state=state, input=dict(elapsed=600, stop=False)))
                self.assertIn('You feel knowledgable!', native['messages'])

    def test_player_expiry_type39_adds_inventory_weight_with_dword_wrapping(self):
        for weight, parameter, arg0, arg1 in ((0, 0, 0, 0), (1, 0xffff, 0x1234, 0xabcd),
                                               (0xfffffff0, 7, 9, 10), (0xffffffff, 0x8000, 1, 2)):
            with self.subTest(weight=weight, parameter=parameter):
                state = dict(self.traces[0]['before'])
                state['records'] = dict(state['records'])
                data = bytearray.fromhex(state['data'])
                player = struct.unpack_from('<H', data, 0x4dea)[0]
                inventory = bytearray.fromhex(state['records'][str(player)])
                struct.pack_into('<I', inventory, 12, weight)
                state['records'][str(player)] = inventory.hex()
                struct.pack_into('<5H', data, 0x4e1e, 1, 0x39, parameter, arg0, arg1)
                state['data'] = data.hex()
                native, _ = self.compare(dict(state=state, input=dict(elapsed=600, stop=False)))
                actual = bytes.fromhex(native['state']['records'][str(player)])
                self.assertEqual(struct.unpack_from('<I', actual, 12)[0], (weight + 20_000) & 0xffffffff)

    def test_world_expiry_type39_adds_inventory_weight_with_dword_wrapping(self):
        for weight, queued in ((0, False), (1, True), (0xfffffff0, False), (0xffffffff, True)):
            with self.subTest(weight=weight, queued=queued):
                state = dict(self.traces[0]['before'])
                state['records'] = dict(state['records'])
                data = bytearray.fromhex(state['data'])
                player = struct.unpack_from('<H', data, 0x4dea)[0]
                inventory = bytearray.fromhex(state['records'][str(player)])
                struct.pack_into('<I', inventory, 12, weight)
                state['records'][str(player)] = inventory.hex()
                struct.pack_into('<5H', data, 0x4de0, 1, 0x39, 0xffff, 0x1234, 0xabcd)
                if queued:
                    handle = state['nextHandle']
                    state['nextHandle'] += 2
                    struct.pack_into('<H', data, 0x4154, handle)
                    state['records'][str(handle)] = struct.pack('<HH5H', 1, 1, 1, 0x39, 0xffff, 0x1234, 0xabcd).hex()
                state['data'] = data.hex()
                native, _ = self.compare(dict(state=state, input=dict(elapsed=600, stop=False)))
                actual = bytes.fromhex(native['state']['records'][str(player)])
                self.assertEqual(struct.unpack_from('<I', actual, 12)[0], (weight + 20_000) & 0xffffffff)

    def test_world_expiry_type3a_reveals_active_level_map(self):
        for parameter in (0, 1, 2, 0xffff):
            for queued in (False, True):
                with self.subTest(parameter=parameter, queued=queued):
                    state = dict(self.traces[0]['before'])
                    state['records'] = dict(state['records'])
                    data = bytearray.fromhex(state['data'])
                    struct.pack_into('<5H', data, 0x4de0, 1, 0x3a, parameter, 0x1234, 0xabcd)
                    if queued:
                        handle = state['nextHandle']
                        state['nextHandle'] += 2
                        struct.pack_into('<H', data, 0x4154, handle)
                        state['records'][str(handle)] = struct.pack('<HH5H', 1, 1, 1, 0x3a, parameter, 0x1234, 0xabcd).hex()
                    state['data'] = data.hex()
                    native, _ = self.compare(dict(state=state, input=dict(elapsed=600, stop=False)))
                    self.assertIn('You feel', ' '.join(native['messages']))

    def test_world_expiry_speed_and_fastness_match_native(self):
        cases = ((0, 0), (0x7fff, 1), (0x8000, 0xffff), (0xffff, 0x8000), (1, 0x7fff))
        for effect, offset in ((0x3c, 0x4d14), (0x40, 0x4d16)):
            for current, delta in cases:
                for queued in (False, True):
                    with self.subTest(effect=effect, current=current, delta=delta, queued=queued):
                        state = dict(self.traces[0]['before'])
                        state['records'] = dict(state['records'])
                        data = bytearray.fromhex(state['data'])
                        struct.pack_into('<H', data, offset, current)
                        struct.pack_into('<5H', data, 0x4de0, 1, effect, delta, 0x1234, 0xabcd)
                        if queued:
                            handle = state['nextHandle']
                            state['nextHandle'] += 2
                            struct.pack_into('<H', data, 0x4154, handle)
                            state['records'][str(handle)] = struct.pack('<HH5H', 1, 1, 1, effect, delta, 0x1234, 0xabcd).hex()
                        state['data'] = data.hex()
                        self.compare(dict(state=state, input=dict(elapsed=600, stop=False)))

    def test_equipment_type39_adds_and_removes_inventory_weight(self):
        for weight, subtract, parameter in ((0, False, 0), (0xffffffff, False, 0xffff),
                                             (1, True, 0x1234), (0, True, 0x8000)):
            with self.subTest(weight=weight, subtract=subtract, parameter=parameter):
                state = dict(self.traces[0]['before'])
                state['records'] = dict(state['records'])
                data = bytearray.fromhex(state['data'])
                player = struct.unpack_from('<H', data, 0x4dea)[0]
                inventory = bytearray.fromhex(state['records'][str(player)])
                struct.pack_into('<I', inventory, 12, weight)
                state['records'][str(player)] = inventory.hex()
                state['data'] = data.hex()
                native, _ = self.compare(dict(operation='equipment-weight-effect', state=state,
                    input=dict(subtract=subtract, parameter=parameter, arg0=0x4321, arg1=0xabcd)))
                actual = bytes.fromhex(native['state']['records'][str(player)])
                delta = -20_000 if subtract else 20_000
                self.assertEqual(struct.unpack_from('<I', actual, 12)[0], (weight + delta) & 0xffffffff)
                self.assertIn('You feel burdened' if not subtract else 'You feel lighter', native['messages'][0])

    def test_equipment_immediate_callbacks_match_native_activation_and_removal(self):
        for effect_type in (*range(1, 8), 10, 11, 12):
            for subtract in (False, True):
                flags = (0,) if effect_type <= 2 else (0, 1, 2, 4, 8, 15)
                for parameter in (0, 1, 0x7fff, 0x8000, 0xffff):
                    for attribute_flags in flags:
                        with self.subTest(effect_type=effect_type, subtract=subtract, parameter=parameter,
                                          attribute_flags=attribute_flags):
                            state = dict(self.traces[0]['before'])
                            data = bytearray.fromhex(state['data'])
                            for offset, value in ((0x4d0e, 12), (0x4d10, 0xfffe), (0x4d12, 4)):
                                struct.pack_into('<H', data, offset, value)
                            for offset in (0x4ce8, 0x4cf0, 0x4cf4, 0x4cf8): data[offset:offset + 4] = bytes((12, 2, 1, 0))
                            data[0x4cec:0x4cf0] = bytes((15, 16, 17, 18))
                            state['data'] = data.hex()
                            native, _ = self.compare(dict(operation='equipment-weight-effect', state=state,
                                input=dict(type=effect_type, subtract=subtract, parameter=parameter,
                                           arg0=attribute_flags, arg1=0x9876)))
                            self.assertEqual(native['nativeEffectDispatches'], [effect_type])

    def test_health_effect_callback_modes_match_native(self):
        initial = (0x7ff0, 0x8000, 0xfff0)
        for mode in (0, 1):
            for flags in (0, 1, 4, 5, 0xffff):
                for parameter in (0, 1, 0x7fff, 0x8000, 0xffff):
                    with self.subTest(mode=mode, flags=flags, parameter=parameter):
                        state = dict(self.traces[0]['before'])
                        data = bytearray.fromhex(state['data'])
                        for offset, value in zip((0x4cfc, 0x4cfe, 0x4d2a), initial):
                            struct.pack_into('<H', data, offset, value)
                        state['data'] = data.hex()
                        native, managed = self.compare(dict(operation='health-effect', state=state,
                            input=dict(mode=mode, flags=flags, parameter=parameter)))
                        actual = bytes.fromhex(native['state']['data'])
                        delta = (parameter if parameter < 0x8000 else parameter - 0x10000)
                        if mode: delta = -delta
                        expected = (initial[0] + delta, initial[1] + delta if flags & 1 else initial[1],
                                    initial[2] + delta if flags & 4 else initial[2])
                        self.assertEqual(tuple(struct.unpack_from('<H', actual, offset)[0]
                                               for offset in (0x4cfc, 0x4cfe, 0x4d2a)),
                                         tuple(value & 0xffff for value in expected))
                        self.assertEqual(native['randomDraws'], [])
                        self.assertEqual(native['messages'], [])

    def test_reserved_equipment_effect_dispatch_1_to_7_matches_native(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-effect-1-7-held-out-reservation.json').read_text())
        self.assertIn(reservation['status'], ('reserved-not-run', 'validated'))
        for case in reservation['cases']:
            with self.subTest(case=case['id']):
                state = dict(self.traces[case['traceIndex']]['before'])
                data = bytearray.fromhex(state['data'])
                for offset, value in ((0x4d0e, 12), (0x4d10, 0xfffe), (0x4d12, 4)):
                    struct.pack_into('<H', data, offset, value)
                for offset in (0x4ce8, 0x4cf0, 0x4cf4, 0x4cf8): data[offset:offset + 4] = bytes((12, 2, 1, 0))
                data[0x4cec:0x4cf0] = bytes((15, 16, 17, 18))
                state['data'] = data.hex()
                native, _ = self.compare(dict(operation='equipment-weight-effect', state=state,
                    input={name: case[name] for name in ('type', 'subtract', 'parameter', 'arg0', 'arg1')}))
                self.assertEqual(native['nativeEffectDispatches'], [case['type']])
                self.assertEqual(native['randomDraws'], [])
        self.assertEqual(len(reservation['cases']), 14)

    def test_equipment_speed_and_fastness_modes_match_native(self):
        for effect_type, current_offset in ((60, 0x4d14), (64, 0x4d16)):
            for subtract, parameter in ((False, 123), (True, 123), (False, 0xff85), (True, 0xff85)):
                with self.subTest(effect_type=effect_type, subtract=subtract, parameter=parameter):
                    state = dict(self.traces[0]['before'])
                    data = bytearray.fromhex(state['data'])
                    struct.pack_into('<H', data, current_offset, 0x3456)
                    state['data'] = data.hex()
                    native, _ = self.compare(dict(operation='equipment-weight-effect', state=state,
                        input=dict(type=effect_type, subtract=subtract, parameter=parameter, arg0=0x4567, arg1=0x89ab)))
                    after = bytes.fromhex(native['state']['data'])
                    delta = -parameter if subtract else parameter
                    self.assertEqual(struct.unpack_from('<H', after, current_offset)[0], (0x3456 + delta) & 0xffff)
                    self.assertEqual(native['nativeEffectDispatches'], [effect_type])

    def test_equipment_combat_callbacks_add_and_remove_native_rows(self):
        rows = {25: ((0x0100, 0x0202, 0), (2, 0x0303, 0), (0x20, 0x0404, 0)),
                26: ((4, 0x0303, 0),)}
        for effect_type, additions in rows.items():
            state = dict(self.traces[0]['before'])
            data = bytearray.fromhex(state['data'])
            struct.pack_into('<H', data, 0x4d26, 1)
            struct.pack_into('<HHH', data, 0x4d70, 0x7777, 0x6666, 0x5555)
            state['data'] = data.hex()
            native, _ = self.compare(dict(operation='equipment-weight-effect', state=state,
                input=dict(type=effect_type, subtract=False, parameter=0x1234, arg0=0xabcd, arg1=0x9876)))
            after = bytes.fromhex(native['state']['data'])
            self.assertEqual(struct.unpack_from('<H', after, 0x4d26)[0], 1 + len(additions))
            self.assertEqual([struct.unpack_from('<HHH', after, 0x4d70 + i * 6) for i in range(1 + len(additions))],
                             [(0x7777, 0x6666, 0x5555), *additions])
            self.assertEqual(native['nativeEffectDispatches'], [effect_type])

        state = dict(self.traces[0]['before'])
        data = bytearray.fromhex(state['data'])
        initial = ((0x0100, 0x0202, 0), (2, 0x0303, 0), (0x20, 0x0404, 0), (0x7777, 0x8888, 0x9999))
        struct.pack_into('<H', data, 0x4d26, 4)
        for i, row in enumerate(initial): struct.pack_into('<HHH', data, 0x4d70 + i * 6, *row)
        state['data'] = data.hex()
        native, _ = self.compare(dict(operation='equipment-weight-effect', state=state,
            input=dict(type=25, subtract=True, parameter=0, arg0=0, arg1=0)))
        after = bytes.fromhex(native['state']['data'])
        self.assertEqual(struct.unpack_from('<H', after, 0x4d26)[0], 1)
        self.assertEqual(struct.unpack_from('<HHH', after, 0x4d70), initial[3])
        self.assertEqual(native['nativeEffectDispatches'], [25])

        state = dict(self.traces[0]['before'])
        data = bytearray.fromhex(state['data'])
        initial = ((0x7777, 0x8888, 0x9999), (4, 0x0303, 0), (0x5555, 0x6666, 0x7777))
        struct.pack_into('<H', data, 0x4d26, 3)
        for i, row in enumerate(initial): struct.pack_into('<HHH', data, 0x4d70 + i * 6, *row)
        state['data'] = data.hex()
        native, _ = self.compare(dict(operation='equipment-weight-effect', state=state,
            input=dict(type=26, subtract=True, parameter=0, arg0=0, arg1=0)))
        after = bytes.fromhex(native['state']['data'])
        self.assertEqual(struct.unpack_from('<H', after, 0x4d26)[0], 2)
        self.assertEqual(struct.unpack_from('<HHH', after, 0x4d70), initial[0])
        self.assertEqual(native['nativeEffectDispatches'], [26])

    def test_equipment_descriptor_and_defense_callbacks_match_native(self):
        for subtract in (False, True):
            state = dict(self.traces[0]['before'])
            data = bytearray.fromhex(state['data'])
            struct.pack_into('<HHH', data, 0x90, 2, 1, 0)
            state['data'] = data.hex()
            native, _ = self.compare(dict(operation='equipment-weight-effect', state=state,
                input=dict(type=13, subtract=subtract, parameter=0x3210, arg0=0x2345, arg1=0x4567)))
            after = bytes.fromhex(native['state']['data'])
            self.assertEqual(struct.unpack_from('<HHH', after, 0x90), (2, 1, 0) if subtract else (0x4567, 0x2345, 0x3210))
            self.assertEqual(native['nativeEffectDispatches'], [13])

            state = dict(self.traces[0]['before'])
            data = bytearray.fromhex(state['data'])
            if subtract:
                rows = ((0x1111, 0x2222, 0x3333), (0x4567, 0x8888, 0x9999), (0xaaaa, 0xbbbb, 0xcccc))
                struct.pack_into('<H', data, 0x4d26, len(rows))
                for i, row in enumerate(rows): struct.pack_into('<HHH', data, 0x4d70 + i * 6, *row)
            else:
                struct.pack_into('<H', data, 0x4d26, 2)
                struct.pack_into('<HHH', data, 0x4d70, 0x1111, 0x2222, 0x3333)
                struct.pack_into('<HHH', data, 0x4d76, 0xaaaa, 0xbbbb, 0xcccc)
            state['data'] = data.hex()
            native, _ = self.compare(dict(operation='equipment-weight-effect', state=state,
                input=dict(type=14, subtract=subtract, parameter=0x4567, arg0=0x1357, arg1=0x2468)))
            after = bytes.fromhex(native['state']['data'])
            self.assertEqual(native['nativeEffectDispatches'], [14])
            self.assertEqual(struct.unpack_from('<H', after, 0x4d26)[0], 3 if not subtract else 2)
            if not subtract:
                self.assertEqual(struct.unpack_from('<HHH', after, 0x4d7c), (0x4567, 0x1357, 0x2468))
            else:
                self.assertEqual(struct.unpack_from('<HHH', after, 0x4d70), (0x1111, 0x2222, 0x3333))
                self.assertEqual(struct.unpack_from('<HHH', after, 0x4d76), (0xaaaa, 0xbbbb, 0xcccc))

            state = dict(self.traces[0]['before'])
            data = bytearray.fromhex(state['data'])
            struct.pack_into('<H', data, 0x4d0e, 0xfff0)
            state['data'] = data.hex()
            native, _ = self.compare(dict(operation='equipment-weight-effect', state=state,
                input=dict(type=56, subtract=subtract, parameter=0x0022, arg0=0, arg1=0)))
            after = bytes.fromhex(native['state']['data'])
            self.assertEqual(struct.unpack_from('<H', after, 0x4d0e)[0], 0xffce if subtract else 0x0012)
            self.assertEqual(native['nativeEffectDispatches'], [56])

    def test_equipment_resistance_callbacks_match_native_with_feedback(self):
        indexes = {**{kind: kind - 35 for kind in range(35, 46)}, 61: 16, 62: 11, 63: 19,
                   70: 15, 71: 18, 72: 17, 73: 20, 93: 21}
        for effect_type, index in indexes.items():
            for subtract in (False, True):
                with self.subTest(effect_type=effect_type, index=index, subtract=subtract):
                    state = dict(self.traces[0]['before'])
                    data = bytearray.fromhex(state['data'])
                    for slot in range(22): struct.pack_into('<h', data, 0x4918 + slot * 2, 0)
                    state['data'] = data.hex()
                    native, _ = self.compare(dict(operation='equipment-weight-effect', state=state,
                        input=dict(type=effect_type, subtract=subtract, parameter=1, arg0=0, arg1=0)))
                    after = bytes.fromhex(native['state']['data'])
                    self.assertEqual(struct.unpack_from('<h', after, 0x4918 + index * 2)[0], -1 if subtract else 1)
                    self.assertEqual(native['nativeEffectDispatches'], [effect_type])

    def test_reserved_effect_3e_callback_modes_match_native(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-effect-3e-held-out-reservation.json').read_text())
        for case in reservation['cases']:
            with self.subTest(case=case['id']):
                state = dict(self.traces[0]['before'])
                data = bytearray.fromhex(state['data'])
                struct.pack_into('<h', data, 0x4918 + 11 * 2, case['resistance'])
                state['data'] = data.hex()
                request = dict(operation='equipment-weight-effect', state=state, input={
                    'type': case['type'], 'subtract': case['subtract'], 'parameter': case['parameter'],
                    'arg0': case['arg0'], 'arg1': case['arg1']})
                native, _ = self.compare(request)
                after = bytes.fromhex(native['state']['data'])
                delta = case['parameter'] if case['parameter'] < 0x8000 else case['parameter'] - 0x10000
                if case['subtract']: delta = -delta
                expected = ((case['resistance'] + delta + 0x8000) & 0xffff) - 0x8000
                self.assertEqual(struct.unpack_from('<h', after, 0x4918 + 11 * 2)[0], expected)
                self.assertEqual(native['nativeEffectDispatches'], [case['type']])
                self.assertEqual(native['randomDraws'], [])

    def test_reserved_combat_row_callback_modes_match_native(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-effect-82-86-held-out-reservation.json').read_text())
        base_rows = reservation['stateSetup']['addRowsBefore']
        for case in reservation['cases']:
            with self.subTest(case=case['id']):
                state = dict(self.traces[0]['before'])
                data = bytearray.fromhex(state['data'])
                mask = reservation['masks'][str(case['type'])]
                rows = [list(row) for row in base_rows]
                if case['subtract']:
                    rows.insert(1, [mask, 0x0303, 0])
                struct.pack_into('<H', data, 0x4d26, len(rows))
                for index, row in enumerate(rows):
                    struct.pack_into('<HHH', data, 0x4d70 + index * 6, *row)
                state['data'] = data.hex()
                request = dict(operation='equipment-weight-effect', state=state, input={
                    'type': case['type'], 'subtract': case['subtract'], 'parameter': 0x5678,
                    'arg0': 0x1234, 'arg1': 0xabcd})
                native, _ = self.compare(request)
                actual = bytes.fromhex(native['state']['data'])
                expected = rows if case['subtract'] else rows + [[mask, 0x0303, 0]]
                if case['subtract']: expected.pop(1)
                count = struct.unpack_from('<H', actual, 0x4d26)[0]
                self.assertEqual(count, len(expected))
                self.assertEqual([struct.unpack_from('<HHH', actual, 0x4d70 + i * 6) for i in range(count)],
                                 [tuple(row) for row in expected])
                self.assertEqual(native['nativeEffectDispatches'], [case['type']])
                self.assertEqual(native['randomDraws'], [])

    def test_reserved_effect_3d_3f_callback_modes_match_native(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-effect-3d-3f-held-out-reservation.json').read_text())
        for case in reservation['cases']:
            with self.subTest(case=case['id']):
                state = dict(self.traces[0]['before'])
                data = bytearray.fromhex(state['data'])
                offset = 0x4918 + case['index'] * 2
                struct.pack_into('<h', data, offset, case['resistance'])
                state['data'] = data.hex()
                request = dict(operation='equipment-weight-effect', state=state, input={
                    'type': case['type'], 'subtract': case['subtract'], 'parameter': case['parameter'],
                    'arg0': case['arg0'], 'arg1': case['arg1']})
                native, _ = self.compare(request)
                after = bytes.fromhex(native['state']['data'])
                delta = case['parameter'] if case['parameter'] < 0x8000 else case['parameter'] - 0x10000
                if case['subtract']: delta = -delta
                expected = ((case['resistance'] + delta + 0x8000) & 0xffff) - 0x8000
                self.assertEqual(struct.unpack_from('<h', after, offset)[0], expected)
                self.assertEqual(native['nativeEffectDispatches'], [case['type']])
                self.assertEqual(native['randomDraws'], [])

    def test_reserved_resistance_callback_boundaries_match_native(self):
        total = 0
        for filename in ('episode-1-effect-23-27-held-out-reservation.json',
                         'episode-1-effect-28-2d-held-out-reservation.json'):
            reservation = json.loads((ROOT / 'analysis/recovery' / filename).read_text())
            for case in reservation['cases']:
                with self.subTest(case=case['id']):
                    state = dict(self.traces[0]['before'])
                    data = bytearray.fromhex(state['data'])
                    index = case['effectType'] - 0x23
                    offset = 0x4918 + index * 2
                    struct.pack_into('<h', data, offset, case['resistance'])
                    state['data'] = data.hex()
                    request = dict(operation='equipment-weight-effect', state=state, input={
                        'type': case['effectType'], 'subtract': case['subtract'],
                        'parameter': case['parameter'], 'arg0': case['arg0'], 'arg1': case['arg1']})
                    native, _ = self.compare(request)
                    after = bytes.fromhex(native['state']['data'])
                    delta = case['parameter'] if case['parameter'] < 0x8000 else case['parameter'] - 0x10000
                    if case['subtract']:
                        delta = -delta
                    expected = ((case['resistance'] + delta + 0x8000) & 0xffff) - 0x8000
                    self.assertEqual(struct.unpack_from('<h', after, offset)[0], expected)
                    self.assertEqual(native['nativeEffectDispatches'], [case['effectType']])
                    self.assertEqual(native['randomDraws'], [])
                    total += 1
        self.assertEqual(total, 55)
        print(f"PASS reserved resistance callbacks 0x23-0x2d: {total} direct arithmetic-boundary cases match native.")

    def test_identified_consumables_factory_identify_use_match_native(self):
        with gzip.open(ROOT / 'evidence/ghidra/sleep-monster-cast-episode-1.json.gz', 'rt') as stream:
            source = next(case for case in json.load(stream)['traces'] if any('fall asleep' in text for text in case['texts']))['before']
        with gzip.open(ROOT / 'analysis/recovery/episode-1-global-cache-arena-regression.json.gz', 'rt') as stream:
            rune_source = json.load(stream)['state']
        potions = sorted({0, 1, 3, 4, 5, 8, 9, 11, 12, 14, 15, 17, *range(18, 27), 28, 29, *range(30, 43)})
        scrolls = [1, 4, 6, 7, 8, 9, 10, 11, 15, 18, *range(25, 30), 38]
        cases = [(1, subtype) for subtype in potions] + [(2, subtype) for subtype in scrolls]
        self.assertEqual(len(cases), 52)
        for kind, subtype in cases:
            with self.subTest(kind=kind, subtype=subtype):
                # Rune requires a resolved destination payload; use the existing
                # real16→9 cache state rather than forging a cache marker.
                original = rune_source if (kind, subtype) == (2, 10) else source
                state = dict(original, records=dict(original['records']))
                data = bytearray.fromhex(state['data'])
                struct.pack_into('<HHH', data, 0x4cfa, 1000, 1000, 1000)
                struct.pack_into('<HH', data, 0x4d00, 0, 100)
                struct.pack_into('<H', data, 0x5ae, 0xffff); struct.pack_into('<H', data, 0xb6, 0)
                if (kind, subtype) == (1, 42):
                    # Gain-Level setup: all normal choices already learned, so this
                    # admission comparison does not require a separate dialog input.
                    for spell in range(32):
                        if data[0x63e + spell * 12] == 255: data[0x63e + spell * 12] = 1
                state.update(data=data.hex(), nextHandle=original.get('nextHandle', max(map(int, state['records'])) + 2))
                created = step(dict(operation='item-factory', state=state,
                    input=dict(kind=kind, subtype=subtype, mode=64, depth=10, attachToBag=True)))
                state, handle = created['state'], created['result']
                self.assertEqual(tuple(bytes.fromhex(state['records'][str(handle)])[:2]), (kind, subtype))
                identified, managed = self.compare(dict(operation='item-identify', state=state, input=dict(handle=handle)),
                    logical_heap_handles=True)
                self.assertEqual(bytes.fromhex(identified['state']['records'][str(handle)])[9] & 1, 1)
                native, managed = self.compare(dict(operation='item-use', state=identified['state'],
                    input=dict(handle=handle, animationClockCentiseconds=list(range(0, 102400, 100)))),
                    logical_heap_handles=True, allowed_data_differences=range(0x4140, 0x4144))
                self.assertNotIn(str(handle), native['state']['records'])
                item = bytes.fromhex(identified['state']['records'][str(handle)])
                count = item[10] & 15
                compact_size = max(22, 12 + count * 10)
                if len(item) != compact_size:
                    # Original10b0:22e6 keeps populated effects, rewrites capacity
                    # to count, and allocates at least22 bytes on save reload.
                    compact = bytearray(item[:compact_size]); compact[10] = count | (count << 4)
                    restored = dict(identified['state'], records=dict(identified['state']['records']))
                    restored['records'][str(handle)] = compact.hex()
                    self.compare(dict(operation='item-use', state=restored,
                        input=dict(handle=handle, animationClockCentiseconds=list(range(0, 102400, 100)))),
                        logical_heap_handles=True, allowed_data_differences=range(0x4140, 0x4144))

    def test_identified_consumable_controls_and_empty_charged_records(self):
        with gzip.open(ROOT / 'evidence/ghidra/sleep-monster-cast-episode-1.json.gz', 'rt') as stream:
            source = next(case for case in json.load(stream)['traces'] if any('fall asleep' in text for text in case['texts']))['before']
        supported = [(1, 2), (1, 6), (1, 7), (1, 10), (1, 13), (1, 16), (1, 27), (2, 5), (2, 31), (3, 0), (4, 0)]
        for kind, subtype in supported + [(2, 12)]:
            with self.subTest(kind=kind, subtype=subtype):
                state = dict(source, records=dict(source['records']))
                data = bytearray.fromhex(state['data'])
                struct.pack_into('<HHH', data, 0x4cfa, 1000, 1000, 1000)
                struct.pack_into('<H', data, 0x5ae, 0xffff); struct.pack_into('<H', data, 0xb6, 0)
                state.update(data=data.hex(), nextHandle=max(map(int, state['records'])) + 2)
                created = step(dict(operation='item-factory', state=state,
                    input=dict(kind=kind, subtype=subtype, mode=65 if kind in (3, 4) else 64, depth=10, attachToBag=True)))
                state, handle = created['state'], created['result']
                if (kind, subtype) in supported:
                    self.compare(dict(operation='item-use', state=state,
                        input=dict(handle=handle, animationClockCentiseconds=list(range(0, 102400, 100)))),
                        logical_heap_handles=True, allowed_data_differences=() if (kind, subtype) == (1, 6) else range(0x4140, 0x4144))
                identified, managed = self.compare(dict(operation='item-identify', state=state, input=dict(handle=handle)),
                    logical_heap_handles=True)
                if (kind, subtype) in supported:
                    self.compare(dict(operation='item-use', state=identified['state'],
                        input=dict(handle=handle, animationClockCentiseconds=list(range(0, 102400, 100)))),
                        logical_heap_handles=True, allowed_data_differences=() if (kind, subtype) == (1, 6) else range(0x4140, 0x4144))
                else:
                    # The SAME original identified105/index10 scroll now pauses
                    # inside the recovered selector, retaining ownership and time.
                    pending=self.managed_step(dict(operation='item-use',state=identified['state'],input=dict(handle=handle)))
                    self.assertIsNone(pending['unsupported'])
                    after=bytes.fromhex(pending['state']['data']);before=bytes.fromhex(identified['state']['data'])
                    self.assertEqual(struct.unpack_from('<H',after,0x3d66)[0],15)
                    self.assertEqual(struct.unpack_from('<H',after,0x4c28)[0],handle)
                    self.assertEqual(after[0x3cfa:0x3cfe],before[0x3cfa:0x3cfe])
                    self.assertEqual(pending['state']['records'],identified['state']['records'])
                    self.assertEqual(pending['randomDraws'],[])
                    # Explicit legacy bag-composition Cancel invokes native1308
                    # and1522 tail through the already-declared partial adapter.
                    completed,_=self.compare(dict(operation='item-use',state=identified['state'],
                        input=dict(handle=handle,cancelIdentify=True)),logical_heap_handles=True)
                    self.assertNotIn(str(handle),completed['state']['records'])

    def test_remaining_immediate_charged_producers_match_native(self):
        with gzip.open(ROOT / 'evidence/ghidra/sleep-monster-cast-episode-1.json.gz', 'rt') as stream:
            ordinary = next(case for case in json.load(stream)['traces'] if any('fall asleep' in text for text in case['texts']))['before']
        with gzip.open(ROOT / 'analysis/recovery/episode-1-global-cache-arena-regression.json.gz', 'rt') as stream:
            arena = json.load(stream)['state']
        executable = (ROOT.parent / 'castwind/castle1/CASTLE1.EXE').read_bytes()
        ne = struct.unpack_from('<I', executable, 60)[0]
        word = lambda offset: struct.unpack_from('<H', executable, offset)[0]
        descriptor = ne + word(ne + 34) + 14 * 8
        builder = executable[word(descriptor) << word(ne + 50):]
        for kind, subtype, procedural in ((3, 6, False), (3, 6, True), (3, 7, False), (4, 3, False), (4, 4, False)):
            with self.subTest(kind=kind, subtype=subtype, procedural=procedural):
                original = arena if procedural or (kind, subtype) == (4, 4) else ordinary
                state = dict(original, records=dict(original['records']))
                data = bytearray.fromhex(state['data'])
                struct.pack_into('<HHH', data, 0x4cfa, 30000, 30000, 30000)
                struct.pack_into('<H', data, 0x5ae, 0xffff); struct.pack_into('<H', data, 0xb6, 0)
                state.update(data=data.hex(), nextHandle=original.get('nextHandle', max(map(int, state['records'])) + 2))
                created = step(dict(operation='item-factory', state=state, input=dict(kind=kind, subtype=subtype, depth=10, attachToBag=True)))
                state, handle = created['state'], created['result']
                before = bytes.fromhex(state['records'][str(handle)])
                native, managed = self.compare(dict(operation='item-use', state=state, input=dict(handle=handle)),
                    logical_heap_handles=True, allowed_data_differences=range(0x4140, 0x4144))
                after = bytes.fromhex(native['state']['records'][str(handle)])
                self.assertEqual(struct.unpack_from('<H', after, 14)[0], struct.unpack_from('<H', before, 14)[0] - 4)
                state = native['state']
                if (kind, subtype) == (4, 4):
                    native, managed = self.compare(dict(operation='player-expiry', state=state, input=dict(elapsed=10)),
                        logical_heap_handles=True, allowed_data_differences=range(0x4140, 0x4144))
                    self.assertEqual(struct.unpack_from('<H', bytes.fromhex(native['state']['data']), 0x96)[0], 9)
                    state = native['state']
                # Prepare the valid last-charge property boundary directly; repeated summons
                # can kill a character, which is unrelated to the charged-record contract.
                state = dict(created['state'], records=dict(created['state']['records']))
                item = bytearray.fromhex(state['records'][str(handle)])
                entry = (0x22d1 if kind == 3 else 0x1f77) + subtype * 14
                base_price, per_charge = struct.unpack_from('<II', builder, entry + 4)
                struct.pack_into('<H', item, 14, 4); struct.pack_into('<I', item, 2, base_price + per_charge)
                state['records'][str(handle)] = item.hex()
                native, managed = self.compare(dict(operation='item-use', state=state, input=dict(handle=handle)),
                    logical_heap_handles=True, allowed_data_differences=range(0x4140, 0x4144))
                state = native['state']
                for _ in range(2):
                    native, managed = self.compare(dict(operation='item-use', state=state, input=dict(handle=handle)),
                        logical_heap_handles=True, allowed_data_differences=range(0x4140, 0x4144))
                    state = native['state']
                    self.assertEqual(bytes.fromhex(state['records'][str(handle)])[9], 3)

    def test_immediate_charged_failure_and_helm_branches(self):
        with gzip.open(ROOT / 'evidence/ghidra/sleep-monster-cast-episode-1.json.gz', 'rt') as stream:
            ordinary = next(case for case in json.load(stream)['traces'] if any('fall asleep' in text for text in case['texts']))['before']
        for kind, subtype in ((3, 7), (4, 3)):
            state = dict(ordinary, records=dict(ordinary['records']))
            data = bytearray.fromhex(state['data']); data[0xce2:0x3ce2] = bytes(0x3000)
            data[0xce2 + (data[0x4d1c] * 64 + data[0x4d1d]) * 3] = 1
            struct.pack_into('<H', data, 0x4eba, 0)
            state.update(data=data.hex(), nextHandle=max(map(int, state['records'])) + 2)
            created = step(dict(operation='item-factory', state=state, input=dict(kind=kind, subtype=subtype, depth=10, attachToBag=True)))
            native, managed = self.compare(dict(operation='item-use', state=created['state'], input=dict(handle=created['result'])),
                logical_heap_handles=True, allowed_data_differences=range(0x4140, 0x4144))
            self.assertEqual(struct.unpack_from('<H', bytes.fromhex(native['state']['data']), 0x4eba)[0], 0)
            self.assertTrue(native['messages'])
        with gzip.open(ROOT / 'analysis/recovery/episode-1-global-cache-arena-regression.json.gz', 'rt') as stream:
            state = json.load(stream)['state']
        created = step(dict(operation='item-factory', state=state, input=dict(kind=4, subtype=4, depth=10, attachToBag=True)))
        source, handle = created['state'], created['result']
        caches = dict(source['levelCaches'], memory=dict(source['levelCaches']['memory']))
        del caches['memory']['9']
        unresolved = dict(source, levelCaches=caches)
        # Native126 only queues the return; missing cache input matters at expiry, not use.
        pending,_=self.compare(dict(operation='item-use',state=unresolved,input=dict(handle=handle)),
            logical_heap_handles=True,allowed_data_differences=range(0x4140,0x4144))
        refused=self.managed_step(dict(operation='player-expiry',state=pending['state'],input=dict(elapsed=10)))
        self.assertIn('without a resolved cache payload',refused['unsupported'])
        self.assertEqual(refused['state'],pending['state']);self.assertEqual(refused['randomDraws'],[])
        blocked = step(dict(operation='item-factory', state=unresolved, input=dict(kind=9, subtype=8, depth=10, attachToBag=True)))['state']
        native, managed = self.compare(dict(operation='item-use', state=blocked, input=dict(handle=handle)),
            logical_heap_handles=True, allowed_data_differences=range(0x4140, 0x4144))
        self.assertNotIn(2, [draw['bound'] for draw in native['randomDraws']])
        # Preserve the existing native-uninitialized-allocation refusal for the new wand producer.
        created = step(dict(operation='item-factory', state=state, input=dict(kind=3, subtype=6, depth=10, attachToBag=True)))
        full, handle = created['state'], created['result']
        full = dict(full, records=dict(full['records'])); data = bytearray.fromhex(full['data']); next_handle = full['nextHandle']
        for index in range(1, 256):
            if struct.unpack_from('<H', data, 0x4960 + index * 2)[0] == 0:
                struct.pack_into('<H', data, 0x4960 + index * 2, next_handle)
                full['records'][str(next_handle)] = bytes(8).hex(); next_handle += 2
        neighbor = 0xce2 + ((data[0x4d1c] - 1) * 64 + data[0x4d1d]) * 3
        data[neighbor] = 1; data[neighbor + 2] = 0
        full.update(data=data.hex(), nextHandle=next_handle)
        refused = self.managed_step(dict(operation='item-use', state=full, input=dict(handle=handle)))
        self.assertIn('initial full object table', refused['unsupported'])
        self.assertEqual(refused['state'], full); self.assertEqual(refused['randomDraws'], [])

    def test_identify_due_attacker_interrupts_before_selection_matches_native(self):
        source = dict(self.traces[0]['before'], records=dict(self.traces[0]['before']['records']))
        source['nextHandle'] = source.get('nextHandle', max(map(int, source['records'])) + 2)
        data = bytearray.fromhex(source['data']); now = struct.unpack_from('<I', data, 0x3cfa)[0]
        data[0x63e + 10 * 12] = 3; struct.pack_into('<H', data, 0x640 + 10 * 12, 600)
        struct.pack_into('<HHH', data, 0x4cfc, 1000, 1000, 100); struct.pack_into('<H', data, 0x5ae, 0xffff)
        registry = struct.unpack_from('<H', data, 0x4eba)[0]
        roster = bytes.fromhex(source['records'][str(registry)])
        for index in range(struct.unpack_from('<H', roster)[0]):
            handle = struct.unpack_from('<H', roster, 4 + index * 2)[0]
            actor = bytearray.fromhex(source['records'][str(handle)])
            struct.pack_into('<I', actor, 14, now if index == 0 else now + 10000)
            source['records'][str(handle)] = actor.hex()
        source['data'] = data.hex()
        created = step(dict(operation='item-factory', state=source,
            input=dict(kind=4, subtype=2, mode=64, depth=10, attachToBag=True)))
        for cancel in (False, True):
            with self.subTest(cancel=cancel):
                native, managed = self.compare(dict(operation='spell-immediate', state=created['state'],
                    input=dict(index=10, **({'cancelIdentify': True} if cancel else {'identifyIndex': 0}))))
                self.assertEqual(native['messages'][-1], 'You are interrupted!')
                self.assertGreater(len(native['randomDraws']), 0)
                self.assertEqual(native['messages'], managed['messages'])

    def ordered_identify_state(self,kind=5,subtype=10):
        state,source_handle=self.inventory_transfer_state(kind=kind,subtype=subtype)
        state=step(dict(operation='inventory-transfer',state=state,input=dict(handle=source_handle,destination='hand')))['state']
        records=dict(state['records']);data=bytearray.fromhex(state['data']);player=struct.unpack_from('<H',data,0x4dea)[0]
        def mark_known(handle,seen):
            if not handle or handle in seen:return
            seen.add(handle);raw=bytearray.fromhex(records[str(handle)]);raw[9]|=1;records[str(handle)]=raw.hex()
            if raw[9]&128:
                for slot in range(struct.unpack_from('<H',raw,36)[0]):mark_known(struct.unpack_from('<H',raw,43+slot*5)[0],seen)
        mark_known(player,set())
        raw=bytearray.fromhex(records[str(source_handle)])[:12]+bytearray(20)
        raw[8]|=4;raw[9]&=254;raw[10]=0x22
        struct.pack_into('<5H',raw,12,0x1069,0,10,0xabcd,0xfedc)
        struct.pack_into('<5H',raw,22,0x1064,0,20,8,0)
        records[str(source_handle)]=raw.hex();struct.pack_into('<H',data,0xb6,0);struct.pack_into('<H',data,0x4cfc,1)
        state=dict(state,data=data.hex(),records=records)
        return state,source_handle,raw

    def learned_remove_curse_state(self,default_creatures=False):
        if default_creatures:original=self.traces[0]['before']
        else:
            with gzip.open(ROOT/'evidence/ghidra/identify-spell-cast-episode-1.json.gz','rt') as stream:
                original=json.load(stream)['traces'][0]['before']
        state=dict(original,records=dict(original['records']),nextHandle=max(map(int,original['records']))+2)
        data=bytearray.fromhex(state['data']);clock=struct.unpack_from('<I',data,0x3cfa)[0]
        registry=struct.unpack_from('<H',data,0x4eba)[0];roster=bytes.fromhex(state['records'][str(registry)])
        for index in range(struct.unpack_from('<H',roster)[0]):
            handle=struct.unpack_from('<H',roster,4+index*2)[0];actor=bytearray.fromhex(state['records'][str(handle)])
            struct.pack_into('<I',actor,14,clock+100000);state['records'][str(handle)]=actor.hex()
        self.assertEqual(struct.unpack_from('<H',data,0x4154)[0],0)
        # Actual original070a104→10a8:0000 learns17; do not invent its learned cost.
        struct.pack_into('<5H',data,0x4de0,1,104,17,0,0);state['data']=data.hex()
        state=step(dict(operation='turn',state=state,input=dict(elapsed=600,stop=False)))['state']
        data=bytes.fromhex(state['data']);self.assertEqual(data[0x63e+17*12],4)
        self.assertEqual(struct.unpack_from('<H',data,0x640+17*12)[0],600)
        self.assertEqual(struct.unpack_from('<H',data,0x4c28)[0],0)
        return state

    def test_learned_cast_resumes_after_world_level_choice_before_item_selector(self):
        state=self.learned_remove_curse_state();data=bytearray.fromhex(state['data'])
        player=struct.unpack_from('<H',data,0x4dea)[0];player_raw=bytes.fromhex(state['records'][str(player)])
        target=next(struct.unpack_from('<H',player_raw,43+i*5)[0] for i in range(13) if struct.unpack_from('<H',player_raw,43+i*5)[0])
        target_raw=bytearray.fromhex(state['records'][str(target)]);target_raw[9]=(target_raw[9]&0xf8)|5
        self.assertEqual(struct.unpack_from('<H',data,0x4154)[0],0)
        struct.pack_into('<HII',data,0x4d04,1,0,0)
        struct.pack_into('<5H',data,0x4de0,1,103,0,0,0)
        state=dict(state,data=data.hex(),records=dict(state['records'],**{str(target):target_raw.hex()}))
        for scenario in ('xp-pending17','choice-then-pending17','choice-then-cancel17','choice-then-cancel10'):
            with self.subTest(scenario=scenario):
                index=10 if scenario.endswith('10') else 17;inputs=dict(index=index)
                if scenario!='xp-pending17':inputs['spellChoices']=[0]
                if scenario=='choice-then-cancel17':inputs['cancelRemoveCurse']=True
                if scenario=='choice-then-cancel10':inputs['cancelIdentify']=True
                request=dict(operation='spell-immediate',state=state,input=inputs)
                native=step(request);after=bytes.fromhex(native['state']['data'])
                xp_pending=scenario=='xp-pending17'
                self.assertEqual(native['pendingSpellChoice'],dict(level=2,choices=[0,1,2,3,4,5]) if xp_pending else None)
                self.assertEqual(native['nativeSpellChoices'],[] if xp_pending else [0])
                self.assertEqual(struct.unpack_from('<H',after,0x4d04)[0],2)
                self.assertEqual(struct.unpack_from('<I',after,0x3cfa)[0]-struct.unpack_from('<I',data,0x3cfa)[0],600)
                self.assertEqual(after[0x4d28],0)
                self.assertEqual(struct.unpack_from('<H',after,0x4c28)[0],0)
                self.assertEqual(struct.unpack_from('<5H',after,0x4de0),(0,103,0,0,0))
                self.assertEqual(struct.unpack_from('<H',after,0x4154)[0],0)
                #1398 refills current mana from the newly raised maximum; do not
                # mistake that native refill for a second debit or cast refund.
                self.assertEqual(struct.unpack_from('<h',after,0x4d00)[0],struct.unpack_from('<h',after,0x4d02)[0])
                self.assertEqual(len(native['randomDraws']),2)
                self.assertEqual(native['messages'],['Welcome to Level 2'] if xp_pending else
                    ['Welcome to Level 2','You learn the spell of Heal Minor Wounds'])
                if index==17:
                    self.assertEqual(native['removeCurseDialog']['pending'],scenario=='choice-then-pending17')
                    self.assertEqual(native['removeCurseDialog']['wholeCallerCompleted'],scenario=='choice-then-cancel17')
                #1398 scripted choices retain the existing learning adapter. Index10
                # explicitCancel likewise retains its legacy131 presentation shim;
                # only17 uses actual131 callbacks here, with no outerWNDPROC claim.
                _,managed=self.compare(request)
                self.assertEqual(managed['pendingSpellChoice'],native['pendingSpellChoice'])
                if index==17:self.assertEqual({k:v for k,v in native['removeCurseDialog'].items() if k!='selectorResults'},managed['removeCurseDialog'])

    def test_learned_remove_curse_pays_before_actual_modal_and_interrupts_before_selector(self):
        original=self.learned_remove_curse_state();data=bytes.fromhex(original['data'])
        player=struct.unpack_from('<H',data,0x4dea)[0];player_raw=bytes.fromhex(original['records'][str(player)])
        target=next(struct.unpack_from('<H',player_raw,43+i*5)[0] for i in range(13) if struct.unpack_from('<H',player_raw,43+i*5)[0])
        target_raw=bytearray.fromhex(original['records'][str(target)]);target_raw[9]=(target_raw[9]&0xf8)|5
        original=dict(original,records=dict(original['records'],**{str(target):target_raw.hex()}))
        for scenario in ('pending','cancel','select','empty-pending','empty-cancel','due-no-attack','due-attacker','overdraw-no','overdraw-yes'):
            with self.subTest(scenario=scenario):
                state=dict(original,records=dict(original['records']));inputs=dict(index=17)
                if scenario.startswith('empty'):
                    empty=bytearray(target_raw);empty[9]=(empty[9]&0xf8)|1;state['records'][str(target)]=empty.hex()
                if scenario in ('cancel','empty-cancel'):inputs['cancelRemoveCurse']=True
                elif scenario=='select':inputs['removeCurseIndex']=0
                if scenario in ('due-no-attack','due-attacker'):
                    if scenario=='due-attacker':state=self.learned_remove_curse_state(default_creatures=True)
                    d=bytearray.fromhex(state['data']);now=struct.unpack_from('<I',d,0x3cfa)[0]
                    struct.pack_into('<HHH',d,0x4cfc,1000,1000,100)
                    if scenario=='due-attacker':struct.pack_into('<H',d,0x5ae,65535)
                    registry=struct.unpack_from('<H',d,0x4eba)[0];roster=bytes.fromhex(state['records'][str(registry)])
                    for index in range(struct.unpack_from('<H',roster)[0]):
                        handle=struct.unpack_from('<H',roster,4+index*2)[0];actor=bytearray.fromhex(state['records'][str(handle)])
                        struct.pack_into('<I',actor,14,now if index==0 else now+10000);state['records'][str(handle)]=actor.hex()
                    state['data']=d.hex()
                if scenario.startswith('overdraw'):
                    d=bytearray.fromhex(state['data']);struct.pack_into('<h',d,0x4d00,0);state['data']=d.hex();inputs['proceed']=scenario=='overdraw-yes'
                request=dict(operation='spell-immediate',state=state,input=inputs)
                native=step(request);before=bytes.fromhex(state['data']);after=bytes.fromhex(native['state']['data'])
                dialog=native['removeCurseDialog'];interrupted=scenario=='due-attacker';declined=scenario=='overdraw-no'
                pending=scenario not in ('cancel','select','empty-cancel','due-attacker','overdraw-no')
                self.assertEqual(dialog['pending'],pending);self.assertEqual(dialog['mode'],25 if pending else 0)
                self.assertEqual(struct.unpack_from('<H',after,0x4c28)[0],0)
                self.assertEqual(struct.unpack_from('<I',after,0x3cfa)[0]-struct.unpack_from('<I',before,0x3cfa)[0],0 if declined else 50 if interrupted else 600)
                mana_before=struct.unpack_from('<h',before,0x4d00)[0]
                self.assertEqual(struct.unpack_from('<h',after,0x4d00)[0],mana_before if declined else mana_before-4)
                self.assertEqual(len(native['randomDraws']),4 if interrupted else 2 if scenario=='overdraw-yes' else 0)
                if interrupted:self.assertEqual(native['messages'][-1],'You are interrupted!')
                elif not scenario.startswith('overdraw'):self.assertEqual(native['messages'],[])
                if scenario=='select':self.assertEqual(bytes.fromhex(native['state']['records'][str(target)])[9]&7,7)
                self.assertEqual(native['oracleContract']['nativeEntry'],'10a8:00e4');self.assertFalse(native['oracleContract']['wholeNativeCommand'])
                _,managed=self.compare(request)
                self.assertEqual({k:v for k,v in dialog.items() if k!='selectorResults'},managed['removeCurseDialog'])
                if interrupted:
                    # Existing learnedIdentify contract permits an explicit decision
                    # to remain unused when the original600-time controller interrupts.
                    self.compare(dict(request,input=dict(inputs,cancelRemoveCurse=True)))

        for wrong in (dict(index=17,identifyIndex=0),dict(index=10,removeCurseIndex=0)):
            with self.subTest(wrong_protocol=wrong):
                request=dict(operation='spell-immediate',state=original,input=wrong)
                with self.assertRaises(ValueError):step(request)
                self.managed.stdin.write(json.dumps(request)+'\n');self.managed.stdin.flush()
                rejected=json.loads(self.managed.stdout.readline())
                self.assertEqual(rejected.get('errorType'),'ArgumentException')
                self.assertIn('Immediate spell step',rejected['error'])

    def test_resource131_unselected_questions_and_double_click_ordered_callers(self):
        scripts=(('pending',[{'command':'ok'}]),('no',[{'command':'ok'},{'proceed':False}]),
            ('yes',[{'command':'ok'},{'proceed':True}]),
            ('retry',[{'command':'double-click'},{'proceed':False},{'command':'ok'},{'proceed':True}]))
        for mode,spell,field in ((15,10,'identifySelections'),(25,17,'removeCurseSelections')):
            for empty in (False,True):
                state,handle,raw=self.ordered_identify_state()
                raw=bytearray(raw);struct.pack_into('<5H',raw,12,0x1069,0,spell,0xabcd,0xfedc)
                raw[9]=(raw[9]&0xf8)|(5 if mode==25 else 0)
                state=dict(state,records=dict(state['records'],**{str(handle):raw.hex()}))
                if empty:
                    probe=step(dict(operation='item-use-command',state=state,input=dict(selectionIndex=7)))
                    dialog=probe['identifyDialog' if mode==15 else 'removeCurseDialog']
                    for target in dialog['eligibleHandles']:
                        item=bytearray.fromhex(state['records'][str(target)])
                        item[9]=item[9]|1 if mode==15 else (item[9]&0xf8)|1
                        state['records'][str(target)]=item.hex()
                for name,decisions in scripts+(() if empty else (('selected-double-click',[{'command':'double-click','index':0}]),
                    ('no-then-selected-ok',[{'command':'ok'},{'proceed':False},{'command':'ok','index':0}]))):
                    with self.subTest(mode=mode,empty=empty,decision=name):
                        request=dict(operation='item-use-command',state=state,input=dict(selectionIndex=7,**{field:decisions}))
                        native,managed=self.compare(request)
                        key='identifyDialog' if mode==15 else 'removeCurseDialog'
                        expected_pending=name in ('pending','no')
                        self.assertEqual(native[key]['pending'],expected_pending)
                        self.assertEqual(managed[key]['pending'],expected_pending)
                        self.assertEqual(managed[key]['selectionConfirmation'],native[key]['selectionConfirmation'])
                        self.assertEqual(managed['selectorQuestions'],native['selectorQuestions'])
                        self.assertEqual(len(native['selectorQuestions']),0 if name=='selected-double-click' else 2 if name=='retry' else 1)
                        if name=='pending':self.assertTrue(native[key]['selectionConfirmation'])
                        else:self.assertIsNone(native[key]['selectionConfirmation'])
                        if empty:self.assertEqual(native[key]['eligibleHandles'],[])

    def test_resource131_temple_question_history_and_previous_mode(self):
        for populated in (False,True):
            scripts=[('pending',[{'command':'ok'}],False),('no',[{'command':'ok'},{'proceed':False}],False),
                ('yes',[{'command':'ok'},{'proceed':True}],True)]
            if populated:scripts.extend([('no-selected',[{'command':'ok'},{'proceed':False},{'command':'ok','index':0}],True),
                ('double-click',[{'command':'double-click','index':0}],True)])
            for name,decisions,close in scripts:
                with self.subTest(populated=populated,decision=name):
                    state=self.temple_entry_state();data=bytearray.fromhex(state['data'])
                    struct.pack_into('<H',data,0x3d66,9);state=dict(state,data=data.hex(),records=dict(state['records']))
                    if populated:
                        player=struct.unpack_from('<H',data,0x4dea)[0]
                        inventory=bytes.fromhex(state['records'][str(player)]);target=struct.unpack_from('<H',inventory,53)[0]
                        raw=bytearray.fromhex(state['records'][str(target)]);raw[9]=(raw[9]&0xf8)|5;state['records'][str(target)]=raw.hex()
                    native,managed=self.compare(dict(operation='church-visit',state=state,input=dict(action=3,services=[0xd0],
                        close=close,removeCurseSelections=decisions)),logical_heap_handles=True,split_multiline_messages=True,
                        normalize_bitmap_handles=True,normalize_actor_refresh=True)
                    self.assertEqual(managed['selectorQuestions'],native['selectorQuestions'])
                    self.assertEqual(managed['selectionConfirmation'],native['templeDialog']['selectionConfirmation'])
                    pending=name in ('pending','no')
                    self.assertEqual(native['templeDialog']['removeCursePending'],pending)
                    self.assertEqual(struct.unpack_from('<H',bytes.fromhex(native['state']['data']),0x3d66)[0],25 if pending else 9)
                    self.assertEqual(len(native['selectorQuestions']),0 if name=='double-click' else 1)

    def test_resource131_learned_curse_question_and_strict_decision_protocol(self):
        state=self.learned_remove_curse_state()
        for decisions in ([{'command':'ok'}],[{'command':'ok'},{'proceed':False}],
                          [{'command':'ok'},{'proceed':True}]):
            with self.subTest(decisions=decisions):
                native,managed=self.compare(dict(operation='spell-immediate',state=state,input=dict(index=17,removeCurseSelections=decisions)))
                self.assertEqual(managed['selectorQuestions'],native['selectorQuestions'])
                self.assertEqual(managed['removeCurseDialog']['selectionConfirmation'],native['removeCurseDialog']['selectionConfirmation'])
                self.assertEqual(len(native['selectorQuestions']),1)
        for decisions in ([None,None],[{'command':'ok','index':65535}]):
            with self.subTest(invalid_learned=decisions):
                request=dict(operation='spell-immediate',state=state,input=dict(index=17,removeCurseSelections=decisions))
                with self.assertRaises(ValueError):step(request)
                self.managed.stdin.write(json.dumps(request,separators=(',',':'))+'\n');self.managed.stdin.flush()
                result=json.loads(self.managed.stdout.readline())
                self.assertEqual(result['errorType'],'ArgumentException')
        state,handle,raw=self.ordered_identify_state()
        for decision in (True,{'proceed':1},{'command':'ok','unknown':1},{'command':'go'}):
            with self.subTest(invalid=decision):
                request=dict(operation='item-use-command',state=state,input=dict(selectionIndex=7,identifySelections=[decision]))
                with self.assertRaises(ValueError):step(request)
                self.managed.stdin.write(json.dumps(request,separators=(',',':'))+'\n');self.managed.stdin.flush()
                result=json.loads(self.managed.stdout.readline())
                self.assertEqual(result['errorType'],'ArgumentException')

    def test_ordered_remove_curse_actual_mode25_source_other_cancel_and_empty(self):
        state,handle,raw=self.ordered_identify_state()
        raw=bytearray(raw);struct.pack_into('<5H',raw,12,0x1069,0,17,0xabcd,0xfedc);raw[9]=(raw[9]&0xf8)|5
        state=dict(state,records=dict(state['records'],**{str(handle):raw.hex()}))
        for decision in ('pending','cancel','source-alias','other','empty-pending','empty-cancel','source-animated'):
            with self.subTest(decision=decision):
                candidate=dict(state,records=dict(state['records']));inputs=dict(selectionIndex=7);target=handle
                if decision=='other':
                    data=bytes.fromhex(state['data']);player=struct.unpack_from('<H',data,0x4dea)[0]
                    player_raw=bytes.fromhex(state['records'][str(player)])
                    target=next(struct.unpack_from('<H',player_raw,43+i*5)[0] for i in range(7) if struct.unpack_from('<H',player_raw,43+i*5)[0])
                    target_raw=bytearray.fromhex(candidate['records'][str(target)]);target_raw[9]=(target_raw[9]&0xf8)|5
                    candidate['records'][str(target)]=target_raw.hex()
                if decision.startswith('empty'):
                    empty_source=bytearray(raw);empty_source[9]=(empty_source[9]&0xf8)|1;candidate['records'][str(handle)]=empty_source.hex()
                if decision in ('cancel','empty-cancel'):inputs['cancelRemoveCurse']=True
                elif decision in ('source-alias','other','source-animated'):inputs['removeCurseIndex']=0
                if decision=='source-animated':
                    animated=bytearray.fromhex(candidate['data']);struct.pack_into('<H',animated,0xb6,1);candidate['data']=animated.hex()
                    inputs['animationClockCentiseconds']=[0,100]
                request=dict(operation='item-use-command',state=candidate,input=inputs)
                native=step(request);after=bytes.fromhex(native['state']['data']);before=bytes.fromhex(candidate['data'])
                pending=decision in ('pending','empty-pending');dialog=native['removeCurseDialog']
                self.assertEqual(dialog['pending'],pending);self.assertEqual(dialog['mode'],25 if pending else 0)
                self.assertEqual(dialog['wholeCallerCompleted'],not pending)
                self.assertEqual(struct.unpack_from('<H',after,0x4c28)[0],handle if pending else 0)
                self.assertEqual(struct.unpack_from('<H',after,0x3d66)[0],25 if pending else 0)
                self.assertEqual(struct.unpack_from('<I',after,0x3cfa)[0]-struct.unpack_from('<I',before,0x3cfa)[0],0 if pending else 50)
                if decision=='source-animated':self.assertEqual(len(native['randomDraws']),300)
                else:self.assertEqual(native['randomDraws'],[])
                self.assertEqual(native['nativeEffectDispatches'],[105] if pending else [105,100])
                self.assertEqual(native['messages'],[] if pending else ['You feel healthier!'])
                self.assertEqual(bytes.fromhex(native['state']['records'][str(handle)])[10:],raw[10:])
                if pending:
                    self.assertEqual(dialog['eligibleHandles'],[] if decision=='empty-pending' else [handle])
                    self.assertEqual(dialog['entries'],[] if decision=='empty-pending' else ['Free Hand: Cursed Amulet of Kings'])
                if decision in ('source-alias','other','source-animated'):
                    before_target=bytes.fromhex(candidate['records'][str(target)]);after_target=bytes.fromhex(native['state']['records'][str(target)])
                    expected=bytearray(before_target);expected[9]|=7;self.assertEqual(after_target,expected)
                elif pending:self.assertEqual(native['state']['records'],candidate['records'])
                else:self.assertEqual(native['state']['records'][str(handle)],candidate['records'][str(handle)])
                _,managed=self.compare(request)
                self.assertEqual({k:v for k,v in dialog.items() if k!='selectorResults'},managed['removeCurseDialog'])

    def test_ordered_remove_curse_consumption_and_live_selector_modes(self):
        for kind in (1,2):
            for cancel in (False,True):
                with self.subTest(kind=kind,cancel=cancel):
                    state,handle,raw=self.ordered_identify_state(kind=kind,subtype=0)
                    raw=bytearray(raw);raw[9]=(raw[9]&0xf8)|5;struct.pack_into('<H',raw,16,17)
                    state=dict(state,records=dict(state['records'],**{str(handle):raw.hex()}))
                    native,managed=self.compare(dict(operation='item-use-command',state=state,input=dict(selectionIndex=7,
                        **({'cancelRemoveCurse':True} if cancel else {'removeCurseIndex':0}))))
                    self.assertNotIn(str(handle),native['state']['records'])
                    before=bytes.fromhex(state['data']);after=bytes.fromhex(native['state']['data'])
                    self.assertEqual(struct.unpack_from('<I',after,0x3cfa)[0]-struct.unpack_from('<I',before,0x3cfa)[0],100)
                    self.assertEqual(native['removeCurseDialog']['completedSelectors'],1)
                    self.assertEqual({k:v for k,v in native['removeCurseDialog'].items() if k!='selectorResults'},managed['removeCurseDialog'])
        for reverse in (False,True):
            with self.subTest(reverse=reverse):
                state,handle,template=self.ordered_identify_state()
                raw=bytearray(template[:12])+bytearray(30);raw[10]=0x33;raw[9]=(raw[9]&0xf8)|(5 if reverse else 4)
                struct.pack_into('<5H',raw,12,0x1069,0,17 if reverse else 10,0xabcd,0xfedc)
                struct.pack_into('<5H',raw,22,0x1069,0,10 if reverse else 17,0x1234,0x9876)
                struct.pack_into('<5H',raw,32,0x1064,0,20,8,0)
                state=dict(state,records=dict(state['records'],**{str(handle):raw.hex()}))
                native,managed=self.compare(dict(operation='item-use-command',state=state,
                    input=dict(selectionIndex=7,identifySelections=[None] if reverse else [0],removeCurseSelections=[0])))
                self.assertEqual(native['nativeEffectDispatches'],[105,105,100])
                result=bytes.fromhex(native['state']['records'][str(handle)])
                self.assertEqual(result[9]&7,7);self.assertEqual(result[10:],raw[10:])
                for key in ('identifyDialog','removeCurseDialog'):
                    self.assertEqual(native[key]['completedSelectors'],1)
                    self.assertEqual({k:v for k,v in native[key].items() if k!='selectorResults'},managed[key])

        # One original-profile target producer precedes the blocking curse
        # selector; its target must survive the modal and be cancelled afterward.
        state,handle,template=self.ordered_identify_state()
        raw=bytearray(template[:12])+bytearray(30);raw[10]=0x33;raw[9]=(raw[9]&0xf8)|5
        struct.pack_into('<5H',raw,12,0x1069,0,3,0xabcd,0xfedc)
        struct.pack_into('<5H',raw,22,0x1069,0,17,0x1234,0x9876)
        struct.pack_into('<5H',raw,32,0x1064,0,20,8,0)
        state=dict(state,records=dict(state['records'],**{str(handle):raw.hex()}))
        native,managed=self.compare(dict(operation='item-use-command',state=state,
            input=dict(selectionIndex=7,removeCurseIndex=0,cancel=True)))
        before=bytes.fromhex(state['data']);after=bytes.fromhex(native['state']['data'])
        self.assertEqual(native['nativeEffectDispatches'][:3],[105,105,100])
        self.assertEqual(bytes.fromhex(native['state']['records'][str(handle)])[9]&7,7)
        self.assertEqual(bytes.fromhex(native['state']['records'][str(handle)])[10:],raw[10:])
        # Native1522 stores kind5 cost50 while032a is pending; action21
        # cancels without advancing0bb0 and leaves that deferred word unchanged.
        self.assertEqual(after[0x3cfa:0x3cfe],before[0x3cfa:0x3cfe])
        self.assertEqual(struct.unpack_from('<H',after,0x32e)[0],50)
        self.assertEqual(struct.unpack_from('<H',after,0x32a)[0],0)
        self.assertEqual(after[0x4d00:0x4d02],before[0x4d00:0x4d02])
        self.assertEqual(native['targetPrompts'],managed['targetPrompts']);self.assertEqual(len(native['targetPrompts']),1)
        self.assertFalse(native['oracleContract']['wholeTargetLifecycle'])
        self.assertEqual({k:v for k,v in native['removeCurseDialog'].items() if k!='selectorResults'},managed['removeCurseDialog'])

    def test_ordered_identify_uses_actual_resource131_pending_select_and_cancel_callbacks(self):
        state,source_handle,raw=self.ordered_identify_state()
        records=state['records'];data=bytearray.fromhex(state['data']);player=struct.unpack_from('<H',data,0x4dea)[0]
        for decision in ('pending','cancel','source','other','source-due','source-animated','source-prior-mode'):
            with self.subTest(decision=decision):
                candidate=dict(state,records=dict(records));inputs=dict(selectionIndex=7)
                target=source_handle
                if decision=='cancel':inputs['cancelIdentify']=True
                elif decision in ('source','other','source-due','source-animated','source-prior-mode'):inputs['identifyIndex']=0
                if decision=='other':
                    player_raw=bytes.fromhex(records[str(player)])
                    target=next(struct.unpack_from('<H',player_raw,43+slot*5)[0] for slot in range(7) if struct.unpack_from('<H',player_raw,43+slot*5)[0])
                    target_raw=bytearray.fromhex(records[str(target)]);target_raw[9]&=254
                    candidate['records'][str(target)]=target_raw.hex()
                if decision=='source-prior-mode':
                    prior_mode=bytearray.fromhex(candidate['data']);struct.pack_into('<H',prior_mode,0x3d66,9);candidate['data']=prior_mode.hex()
                if decision=='source-due':
                    registry=struct.unpack_from('<H',data,0x4eba)[0]
                    actor=struct.unpack_from('<H',bytes.fromhex(records[str(registry)]),4)[0]
                    actor_raw=bytearray.fromhex(records[str(actor)])
                    struct.pack_into('<I',actor_raw,14,struct.unpack_from('<I',data,0x3cfa)[0])
                    candidate['records'][str(actor)]=actor_raw.hex()
                if decision=='source-animated':
                    animated_data=bytearray(data);struct.pack_into('<H',animated_data,0xb6,1)
                    candidate['data']=animated_data.hex();inputs['animationClockCentiseconds']=[0,100]
                request=dict(operation='item-use-command',state=candidate,input=inputs)
                native=step(request);after=bytes.fromhex(native['state']['data']);dialog=native['identifyDialog']
                self.assertEqual(dialog['pending'],decision=='pending')
                self.assertEqual(dialog['wholeCallerCompleted'],decision!='pending')
                if decision=='pending':
                    self.assertEqual(dialog['entries'],['Free Hand: An Amulet'])
                    self.assertEqual(dialog['eligibleHandles'],[source_handle])
                    self.assertEqual(struct.unpack_from('<H',after,0x3d66)[0],15)
                    self.assertEqual(struct.unpack_from('<H',after,0x4c28)[0],source_handle)
                    self.assertEqual(native['nativeEffectDispatches'],[105])
                    self.assertEqual(native['messages'],[])
                    self.assertEqual(after[0x3cfa:0x3cfe],data[0x3cfa:0x3cfe])
                else:
                    self.assertEqual(native['nativeEffectDispatches'][:2],[105,100])
                    self.assertEqual(struct.unpack_from('<H',after,0x3d66)[0],0)
                    self.assertEqual(struct.unpack_from('<H',after,0x4c28)[0],0)
                    self.assertEqual(struct.unpack_from('<I',after,0x3cfa)[0]-struct.unpack_from('<I',data,0x3cfa)[0],50)
                    self.assertEqual(bytes.fromhex(native['state']['records'][str(source_handle)])[10:],raw[10:])
                    self.assertEqual(bytes.fromhex(native['state']['records'][str(target)])[9]&1,0 if decision=='cancel' else 1)
                    self.assertIn('You feel healthier!',native['messages'])
                    if decision=='source-due':self.assertEqual(native['randomDraws'],[])
                    if decision=='source-animated':self.assertEqual(len(native['randomDraws']),300)
                _,managed=self.compare(request)
                self.assertEqual({k:v for k,v in dialog.items() if k!='selectorResults'},managed['identifyDialog'])

    def test_ordered_identify_consumed_sources_and_compound_modal_return(self):
        for kind in (1,2):
            for cancel in (False,True):
                with self.subTest(kind=kind,cancel=cancel):
                    state,handle,raw=self.ordered_identify_state(kind=kind,subtype=0)
                    request=dict(operation='item-use-command',state=state,input=dict(selectionIndex=7,
                        **({'cancelIdentify':True} if cancel else {'identifyIndex':0})))
                    native,managed=self.compare(request)
                    self.assertNotIn(str(handle),native['state']['records'])
                    self.assertEqual(native['nativeEffectDispatches'][:2],[105,100])
                    before=bytes.fromhex(state['data']);after=bytes.fromhex(native['state']['data'])
                    self.assertEqual(struct.unpack_from('<I',after,0x3cfa)[0]-struct.unpack_from('<I',before,0x3cfa)[0],100)
                    self.assertEqual(native['identifyDialog']['completedSelectors'],1)
                    self.assertFalse(managed['identifyDialog']['pending'])
        for scenario in ('two-identify-complete','two-identify-pending','target-before-identify','heal-before-identify-pending'):
            with self.subTest(scenario=scenario):
                state,handle,raw=self.ordered_identify_state()
                raw=raw[:12]+bytearray(30);raw[10]=0x33
                first_heal=scenario=='heal-before-identify-pending'
                struct.pack_into('<5H',raw,12,0x1064 if first_heal else 0x1069,0,20 if first_heal else 3 if scenario=='target-before-identify' else 10,8 if first_heal else 0xabcd,0 if first_heal else 0xfedc)
                struct.pack_into('<5H',raw,22,0x1069,0,10,0x1234,0x9876)
                struct.pack_into('<5H',raw,32,0x1064,0,20,8,0)
                state['records'][str(handle)]=raw.hex()
                inputs=dict(selectionIndex=7,identifySelections=[] if first_heal else [0,None] if scenario=='two-identify-complete' else [0])
                if first_heal:
                    data=bytearray.fromhex(state['data']);struct.pack_into('<H',data,0xb6,1);state['data']=data.hex()
                    inputs['animationClockCentiseconds']=[0,100]
                if scenario=='target-before-identify':inputs['cancel']=True
                native,managed=self.compare(dict(operation='item-use-command',state=state,input=inputs))
                pending=scenario in ('two-identify-pending','heal-before-identify-pending')
                self.assertEqual(native['identifyDialog']['pending'],pending)
                self.assertEqual(native['identifyDialog']['completedSelectors'],0 if first_heal else 2 if scenario=='two-identify-complete' else 1)
                self.assertEqual({k:v for k,v in native['identifyDialog'].items() if k!='selectorResults'},managed['identifyDialog'])
                self.assertEqual(native['nativeEffectDispatches'][:2],[100,105] if first_heal else [105,105])
                if first_heal:
                    self.assertEqual(len(native['randomDraws']),300)
                    self.assertEqual(native['messages'],['You feel healthier!'])
                after=bytes.fromhex(native['state']['data'])
                self.assertEqual(struct.unpack_from('<H',after,0x4c28)[0],handle if pending else 0)
                self.assertEqual(bytes.fromhex(native['state']['records'][str(handle)])[10:],raw[10:])

    def test_identify_selector_learned_and_staff_match_native(self):
        with gzip.open(ROOT / 'evidence/ghidra/identify-spell-cast-episode-1.json.gz', 'rt') as stream:
            source = json.load(stream)['traces'][0]['before']
        source['nextHandle'] = max(map(int, source['records'])) + 2
        for cancel in (False, True):
            with self.subTest(producer='learned', cancel=cancel):
                self.compare(dict(operation='spell-immediate', state=source,
                    input=dict(index=10, **({'cancelIdentify': True} if cancel else {'identifyIndex': 0}))))
        for identified in (False, True):
            for cancel in (False, True):
                with self.subTest(producer='staff', identified=identified, cancel=cancel):
                    created = step(dict(operation='item-factory', state=source,
                        input=dict(kind=4, subtype=2, mode=64, depth=10, attachToBag=True)))
                    state, handle = created['state'], created['result']
                    if identified:
                        raw = bytearray.fromhex(state['records'][str(handle)]); raw[9] |= 1
                        state['records'][str(handle)] = raw.hex()
                    native, managed = self.compare(dict(operation='item-use', state=state,
                        input=dict(handle=handle, **({'cancelIdentify': True} if cancel else {'identifyIndex': 0}))))
                    self.assertIsNone(managed.get('unsupported'))
                    self.assertEqual(int.from_bytes(bytes.fromhex(native['state']['records'][str(handle)])[14:16], 'little'),
                        int.from_bytes(bytes.fromhex(state['records'][str(handle)])[14:16], 'little') - 4)

    def test_restored_charged_record_capacity_matches_native_use(self):
        with gzip.open(ROOT / 'evidence/ghidra/identify-spell-cast-episode-1.json.gz', 'rt') as stream:
            source = json.load(stream)['traces'][0]['before']
        source['nextHandle'] = max(map(int, source['records'])) + 2
        for kind, subtype, capacity in ((kind, subtype, capacity) for kind, subtype in ((4, 2), (3, 1), (3, 0), (4, 0))
                                        for capacity in ((0, 1, 3, 15) if subtype == 0 else (2, 3, 4, 15))):
            with self.subTest(kind=kind, subtype=subtype, capacity=capacity):
                created = step(dict(operation='item-factory', state=source,
                    input=dict(kind=kind, subtype=subtype, mode=64, depth=10, attachToBag=True)))
                handle = created['result']; state = created['state']
                count = 0 if subtype == 0 else 2
                length = max(22, 12 + capacity * 10)
                raw = bytearray.fromhex(state['records'][str(handle)])[:max(22, 12 + count * 10)]
                raw += bytearray([0xab] * (length - len(raw)))
                raw[9] |= 1; raw[10] = capacity << 4 | count
                state['records'][str(handle)] = raw.hex()
                native, managed = self.compare(dict(operation='item-use', state=state,
                    input=dict(handle=handle, cancelIdentify=True) if kind == 4 and subtype != 0 else dict(handle=handle, cancel=True)))
                self.assertIsNone(managed.get('unsupported'))
                self.assertEqual(len(bytes.fromhex(native['state']['records'][str(handle)])), length)

    def test_identify_staff_can_identify_itself_and_reuse_remaining_charges(self):
        with gzip.open(ROOT / 'evidence/ghidra/identify-spell-cast-episode-1.json.gz', 'rt') as stream:
            source = json.load(stream)['traces'][0]['before']
        source['nextHandle'] = max(map(int, source['records'])) + 2
        created = step(dict(operation='item-factory', state=source,
            input=dict(kind=4, subtype=2, mode=64, depth=10, attachToBag=True)))
        handle = created['result']
        first, _ = self.compare(dict(operation='item-use', state=created['state'], input=dict(handle=handle, identifyIndex=1)))
        self.assertEqual(bytes.fromhex(first['state']['records'][str(handle)])[9] & 1, 1)
        second, managed = self.compare(dict(operation='item-use', state=first['state'], input=dict(handle=handle, cancelIdentify=True)))
        self.assertIsNone(managed.get('unsupported'))
        self.assertEqual(int.from_bytes(bytes.fromhex(second['state']['records'][str(handle)])[14:16], 'little'),
            int.from_bytes(bytes.fromhex(first['state']['records'][str(handle)])[14:16], 'little') - 4)

    def test_identify_selector_family_and_record_knowledge_matches_native(self):
        with gzip.open(ROOT / 'evidence/ghidra/identify-spell-cast-episode-1.json.gz', 'rt') as stream:
            source = json.load(stream)['traces'][0]['before']
        source['nextHandle'] = max(map(int, source['records'])) + 2
        for kind, subtype, knowledge in ((1, 2, 0x3d6c), (2, 5, 0x3d7c), (3, 1, 0x4100), (4, 2, 0x3d81)):
            created = step(dict(operation='item-factory', state=source,
                input=dict(kind=kind, subtype=subtype, mode=64, depth=10, attachToBag=True)))
            target = created['result']
            fallback = step(dict(operation='item-factory', state=created['state'],
                input=dict(kind=6, subtype=2, mode=64, depth=10, attachToBag=True)))
            for family_known, record_known in ((False, False), (True, False), (True, True)):
                with self.subTest(kind=kind, family=family_known, record=record_known):
                    state = dict(fallback['state'], records=dict(fallback['state']['records']))
                    data = bytearray.fromhex(state['data'])
                    data[knowledge + (subtype >> 3)] = (data[knowledge + (subtype >> 3)] & ~(1 << (subtype & 7))) | (int(family_known) << (subtype & 7))
                    state['data'] = data.hex()
                    raw = bytearray.fromhex(state['records'][str(target)]); raw[9] = (raw[9] & 0xfe) | int(record_known)
                    state['records'][str(target)] = raw.hex()
                    other = bytearray.fromhex(state['records'][str(fallback['result'])]); other[9] &= 0xfe
                    state['records'][str(fallback['result'])] = other.hex()
                    expected = fallback['result'] if record_known or family_known and not raw[8] & 0x20 else target
                    native, _ = self.compare(dict(operation='spell-immediate', state=state,
                        input=dict(index=10, identifyIndex=1)))
                    self.assertEqual(bytes.fromhex(native['state']['records'][str(expected)])[9] & 1, 1)

    def test_identify_selector_equipment_belt_bag_ground_order_matches_native(self):
        with gzip.open(ROOT / 'evidence/ghidra/identify-spell-cast-episode-1.json.gz', 'rt') as stream:
            source = json.load(stream)['traces'][0]['before']
        source = dict(source, records=dict(source['records']), nextHandle=max(map(int, source['records'])) + 2)
        data = bytearray.fromhex(source['data']); player = struct.unpack_from('<H', data, 0x4dea)[0]
        player_record = bytearray.fromhex(source['records'][str(player)])
        dagger = struct.unpack_from('<H', player_record, 43 + 2 * 5)[0]
        bag = struct.unpack_from('<H', player_record, 43 + 13 * 5)[0]
        template = bytes.fromhex(source['records'][str(bag)])
        def allocate(raw):
            handle = source['nextHandle']; source['nextHandle'] += 2
            source['records'][str(handle)] = bytes(raw).hex(); return handle
        def container(child, kind):
            raw = bytearray(template[:40]) + bytearray(10)
            raw[0] = kind; raw[9] |= 1
            struct.pack_into('<HH', raw, 36, 1, 2); struct.pack_into('<H', raw, 43, child)
            return raw
        belt_child = allocate(bytes.fromhex(source['records'][str(dagger)]))
        bag_child = allocate(bytes.fromhex(source['records'][str(dagger)]))
        ground_child = allocate(bytes.fromhex(source['records'][str(dagger)]))
        belt = allocate(container(belt_child, 15)); ground = allocate(container(ground_child, 16))
        source['records'][str(bag)] = container(bag_child, 16).hex()
        struct.pack_into('<H', player_record, 43 + 4 * 5, belt)
        source['records'][str(player)] = player_record.hex()
        index = next(i for i in range(1, 256) if struct.unpack_from('<H', data, 0x4960 + i * 2)[0] == 0)
        obj = bytearray(8); struct.pack_into('<H', obj, 2, ground)
        obj[6:8] = data[0x4d1c:0x4d1e]
        object_handle = allocate(obj); struct.pack_into('<H', data, 0x4960 + index * 2, object_handle)
        cell = 0xce2 + (data[0x4d1c] * 64 + data[0x4d1d]) * 3
        data[cell + 2] = index; source['data'] = data.hex()
        for selection, expected in enumerate((dagger, belt_child, bag_child, ground_child)):
            with self.subTest(selection=selection, expected=expected):
                native, _ = self.compare(dict(operation='spell-immediate', state=source,
                    input=dict(index=10, identifyIndex=selection)))
                self.assertEqual(bytes.fromhex(native['state']['records'][str(expected)])[9] & 1, 1)

    def test_all_native_cloak_subtypes_public_equipment_match(self):
        source = self.traces[0]['before']
        for subtype, curse in [*((index, False) for index in range(8)), (2, True)]:
            with self.subTest(subtype=subtype, curse=curse):
                state = dict(source, records=dict(source['records']))
                data = bytearray.fromhex(state['data'])
                struct.pack_into('<HH', data, 0x4cfc, 1000, 100)
                struct.pack_into('<H', data, 0x5ae, 0xffff)
                state['data'] = data.hex()
                created = step(dict(operation='item-factory', state=state,
                    input=dict(kind=12, subtype=subtype, mode=64 if subtype == 0 else 0, depth=10, attachToBag=True)))
                state = created['state']; handle = created['result']
                raw = bytearray.fromhex(state['records'][str(handle)])
                self.assertEqual(tuple(raw[:2]), (12, subtype))
                if curse:
                    raw[9] = 4; struct.pack_into('<H', raw, 16, 0xfffb)  # Valid negative protection enchantment (-1)*5.
                    state['records'][str(handle)] = raw.hex()
                native, managed = self.compare(dict(operation='inventory-transfer', state=state,
                    input=dict(handle=handle, destination='equipment', slot=11)), logical_heap_handles=True,
                    allowed_data_differences=range(0x4140, 0x4144))
                after = bytes.fromhex(native['state']['data'])
                player = struct.unpack_from('<H', after, 0x4dea)[0]
                self.assertEqual(struct.unpack_from('<H', bytes.fromhex(native['state']['records'][str(player)]), 43 + 11 * 5)[0], handle)
                if subtype == 6:
                    self.assertEqual(struct.unpack_from('<H', after, 0x4d0e)[0], struct.unpack_from('<H', bytes.fromhex(state['data']), 0x4d0e)[0])
                equipped = native['state']
                native, managed = self.compare(dict(operation='inventory-transfer', state=equipped,
                    input=dict(handle=handle, destination='bag')), logical_heap_handles=True,
                    allowed_data_differences=range(0x4140, 0x4144))
                self.assertEqual(struct.unpack_from('<H', bytes.fromhex(native['state']['records'][str(player)]), 43 + 11 * 5)[0], handle if curse else 0)
                if curse:
                    self.assertEqual(native['randomDraws'], [])
                    self.assertEqual(native['messages'], ["It's cursed! You can't move it!"])
                    self.assertEqual(native['state']['records'],equipped['records'])
                    self.assertEqual(bytes.fromhex(native['state']['data'])[0x3cfa:0x3cfe],bytes.fromhex(equipped['data'])[0x3cfa:0x3cfe])

    def test_consumed_target_scroll_native_producers_match(self):
        with gzip.open(ROOT / 'evidence/ghidra/sleep-monster-cast-episode-1.json.gz', 'rt') as stream:
            trace = next(case for case in json.load(stream)['traces'] if any('fall asleep' in text for text in case['texts']))
        for subtype, spell in ((3, 3), (14, 7), (16, 6), (19, 16), (20, 15), (21, 13), (22, 23), (23, 24), (30, 33), (33, 29), (34, 34), (35, 35), (36, 28), (37, 31)):
            for ratio in (1, 2):
                state = dict(trace['before'], records=dict(trace['before']['records']))
                data = bytearray.fromhex(state['data'])
                struct.pack_into('<HHH', data, 0x4cfc, 1000, 100, 0)
                struct.pack_into('<H', data, 0x5ae, 0xffff); struct.pack_into('<H', data, 0xb6, 0)
                struct.pack_into('<HH', data, 0x4d14, 100, 100 * ratio)
                state.update(data=data.hex(), nextHandle=max(map(int, state['records'])) + 2)
                created = step(dict(operation='item-factory', state=state, input=dict(kind=2, subtype=subtype, mode=64, depth=10, attachToBag=True)))
                state, handle = created['state'], created['result']
                for action in ('pending', 'complete', 'cancel'):
                    with self.subTest(subtype=subtype, spell=spell, ratio=ratio, action=action):
                        inputs = dict(handle=handle)
                        if action == 'complete': inputs['target'] = trace['target']
                        if action == 'cancel': inputs['cancel'] = True
                        native, managed = self.compare(dict(operation='item-use', state=state, input=inputs), logical_heap_handles=True,
                            allowed_data_differences=range(0x4140, 0x4144))
                        after = bytes.fromhex(native['state']['data'])
                        self.assertNotIn(str(handle), native['state']['records'])
                        self.assertEqual(after[0x3d7c + (subtype >> 3)] & (1 << (subtype & 7)), 1 << (subtype & 7))
                        self.assertEqual(struct.unpack_from('<H', after, 0x830)[0], spell if action == 'pending' else 0xffff)
                        self.assertEqual(struct.unpack_from('<H', after, 0x32e)[0], 100 * ratio)

    def test_consumed_target_scroll_properties_and_shop_close_match(self):
        with gzip.open(ROOT / 'evidence/ghidra/sleep-monster-cast-episode-1.json.gz', 'rt') as stream:
            trace = next(case for case in json.load(stream)['traces'] if any('fall asleep' in text for text in case['texts']))
        for shop in (False, True):
            for kind, subtype in ((2, 3), (3, 8)):
                for action in ('pending', 'complete', 'cancel'):
                    with self.subTest(shop=shop, kind=kind, action=action):
                        state = dict(trace['before'], records=dict(trace['before']['records']))
                        data = bytearray.fromhex(state['data'])
                        struct.pack_into('<HHH', data, 0x4cfc, 1000, 100, 0)
                        struct.pack_into('<H', data, 0x5ae, 0xffff); struct.pack_into('<H', data, 0xb6, 0)
                        state.update(data=data.hex(), nextHandle=max(map(int, state['records'])) + 2)
                        created = step(dict(operation='item-factory', state=state, input=dict(kind=kind, subtype=subtype, mode=64, depth=10, attachToBag=True)))
                        state, handle = created['state'], created['result']
                        if kind == 2:
                            item = bytearray.fromhex(state['records'][str(handle)])
                            # The operation is the descriptor, independent of subtype,
                            # price, identification and allocation's spare descriptors.
                            item[1] = 38; item[9] |= 1; struct.pack_into('<I', item, 2, 12345)
                            item[10] = 0x31; item.extend(bytes(20))
                            state['records'][str(handle)] = item.hex()
                        if shop:
                            data = bytearray.fromhex(state['data'])
                            index = next(i for i in range(1, 256) if struct.unpack_from('<H', data, 0x4960 + i * 2)[0] == 0)
                            obj_handle = state['nextHandle']; state['nextHandle'] += 2
                            struct.pack_into('<H', data, 0x4960 + index * 2, obj_handle)
                            data[0xce2 + (data[0x4d1c] * 64 + data[0x4d1d]) * 3 + 2] = index
                            data[0x4d1e:0x4d20] = data[0x4d1c:0x4d1e]
                            data[0x4d1f] -= 1
                            data[0x4eb6] = 2; struct.pack_into('<HH', data, 0x5ae, 0, 0)
                            player = bytes.fromhex(state['records'][str(struct.unpack_from('<H', data, 0x4dea)[0])])
                            state['records'][str(obj_handle)] = struct.pack('<4H', 0, struct.unpack_from('<H', player, 0x3f)[0], 0, 0).hex()
                            state['data'] = data.hex()
                        inputs = dict(handle=handle)
                        if action == 'complete': inputs['target'] = trace['target']
                        if action == 'cancel': inputs['cancel'] = True
                        native, _ = self.compare(dict(operation='item-use', state=state, input=inputs), logical_heap_handles=True,
                            allowed_data_differences=range(0x4140, 0x4144))
                        after = bytes.fromhex(native['state']['data'])
                        self.assertEqual(after[0x4eb6], 1)
                        self.assertEqual(struct.unpack_from('<H', after, 0x5ae)[0], 0xffff)
                        if shop:
                            self.assertEqual(struct.unpack_from('<H', bytes.fromhex(native['state']['records'][str(obj_handle)]), 2)[0], 0)

    def test_charged_target_wand_native_producers_match(self):
        with gzip.open(ROOT / 'evidence/ghidra/sleep-monster-cast-episode-1.json.gz', 'rt') as stream:
            trace = next(case for case in json.load(stream)['traces'] if any('fall asleep' in text for text in case['texts']))
        for subtype, spell in ((8, 23), (11, 24), (12, 33), (13, 34), (15, 35), (16, 13), (17, 31), (18, 29), (19, 28)):
            with self.subTest(subtype=subtype, spell=spell):
                state = dict(trace['before'], records=dict(trace['before']['records']))
                data = bytearray.fromhex(state['data']); struct.pack_into('<HHH', data, 0x4cfc, 1000, 100, 0)
                struct.pack_into('<H', data, 0x5ae, 0xffff); struct.pack_into('<H', data, 0xb6, 0)
                state.update(data=data.hex(), nextHandle=max(map(int, state['records'])) + 2)
                created = step(dict(operation='item-factory', state=state, input=dict(kind=3, subtype=subtype, depth=10, attachToBag=True)))
                state = created['state']
                # Native factory allocates the returned item first, then any record growth.
                handle = max(map(int, trace['before']['records'])) + 2
                self.assertEqual(bytes.fromhex(state['records'][str(handle)])[:2], bytes((3, subtype)))
                for action in ('pending', 'pending-false', 'complete', 'cancel'):
                    with self.subTest(action=action):
                        inputs = dict(handle=handle)
                        if action == 'pending-false': inputs['cancel'] = False
                        if action == 'complete': inputs['target'] = trace['target']
                        if action == 'cancel': inputs['cancel'] = True
                        native, managed = self.compare(dict(operation='item-use', state=state, input=inputs), logical_heap_handles=True,
                            allowed_data_differences=range(0x4140, 0x4144))
                        after = bytes.fromhex(native['state']['data']); before = bytes.fromhex(state['records'][str(handle)])
                        item = bytes.fromhex(native['state']['records'][str(handle)])
                        self.assertEqual(struct.unpack_from('<H', item, 14)[0], struct.unpack_from('<H', before, 14)[0] - 4)
                        self.assertEqual(struct.unpack_from('<H', after, 0x4d00)[0], 0)
                        self.assertEqual(after[0x4100 + (subtype >> 3)] & (1 << (subtype & 7)), 1 << (subtype & 7))
                        self.assertEqual(struct.unpack_from('<H', after, 0x830)[0], spell if action in ('pending', 'pending-false') else 0xffff)

    def test_charged_target_wand_last_zero_dead_charge_states_match(self):
        with gzip.open(ROOT / 'evidence/ghidra/sleep-monster-cast-episode-1.json.gz', 'rt') as stream:
            trace = next(case for case in json.load(stream)['traces'] if any('fall asleep' in text for text in case['texts']))
        for subtype in (8, 11, 12, 13, 15, 16, 17, 18, 19):
            with self.subTest(subtype=subtype):
                state = dict(trace['before'], records=dict(trace['before']['records']))
                data = bytearray.fromhex(state['data']); struct.pack_into('<HHH', data, 0x4cfc, 1000, 100, 0)
                struct.pack_into('<H', data, 0x5ae, 0xffff); struct.pack_into('<H', data, 0xb6, 0)
                data[0x4100 + (subtype >> 3)] = 255
                struct.pack_into('<HH', data, 0x4d14, 2, 3)  # Non-unit action scaling, applied again at target completion.
                state.update(data=data.hex(), nextHandle=max(map(int, state['records'])) + 2)
                handle = state['nextHandle']
                state = step(dict(operation='item-factory', state=state, input=dict(kind=3, subtype=subtype, depth=10, attachToBag=True)))['state']
                while struct.unpack_from('<H', bytes.fromhex(state['records'][str(handle)]), 14)[0] >> 2 > 1:
                    state = step(dict(operation='item-use', state=state, input=dict(handle=handle, cancel=True)))['state']
                native, _ = self.compare(dict(operation='item-use', state=state, input=dict(handle=handle, cancel=True)),
                    logical_heap_handles=True, allowed_data_differences=range(0x4140, 0x4144))
                drained = bytes.fromhex(native['state']['records'][str(handle)])
                self.assertEqual(struct.unpack_from('<H', drained, 14)[0], 0)
                self.assertEqual(drained[9], 2)
                for dead in (False, True):
                    native, _ = self.compare(dict(operation='item-use', state=native['state'], input=dict(handle=handle, target=trace['target'])),
                        logical_heap_handles=True, allowed_data_differences=range(0x4140, 0x4144))
                    self.assertEqual(bytes.fromhex(native['state']['records'][str(handle)])[9], 3)
                    self.assertEqual(native['messages'][0], 'Phhhhttt')

    def test_public_world_effect_target_callbacks_match_native(self):
        source = self.traces[0]['before']
        for index in (13, 23, 24, 28, 29, 31, 33, 34, 35):
            with self.subTest(index=index):
                state = dict(source, records=dict(source['records']))
                data = bytearray.fromhex(source['data'])
                for pointer in (0x504, 0x506, 0x4154, 0x4ce6, 0x4eba): struct.pack_into('<H', data, pointer, 0)
                struct.pack_into('<5H', data, 0x4de0, 1, 0x69, index, 0, 0)
                data[0x4c56:0x4c59] = bytes((11, 4, 9))
                struct.pack_into('<H', data, 0x5ae, 0xffff)
                state['data'] = data.hex()
                native, managed = self.compare(dict(operation='player-search', state=state, input=dict(action=42)),
                    logical_heap_handles=True, allowed_data_differences=range(0x4140, 0x4144))
                after = bytes.fromhex(managed['state']['data'])
                self.assertEqual(struct.unpack_from('<H', after, 0x830)[0], index)
                self.assertEqual(struct.unpack_from('<H', after, 0x98)[0], 6)

    def test_win16_muldiv_matches_supplied_gdi_instructions(self):
        from unicorn import Uc, UC_ARCH_X86, UC_MODE_16
        from unicorn.x86_const import UC_X86_REG_CS, UC_X86_REG_IP, UC_X86_REG_SS, UC_X86_REG_SP, UC_X86_REG_BP, UC_X86_REG_AX, UC_X86_REG_DX
        import itertools
        import random
        gdi = (ROOT.parent / 'WINDOWS/SYSTEM/GDI.EXE').read_bytes()
        word = lambda p: struct.unpack_from('<H', gdi, p)[0]
        ne = struct.unpack_from('<I', gdi, 60)[0]; cursor = ne + word(ne + 4); ordinal = 1
        entries = {}
        while gdi[cursor]:
            count, segment = gdi[cursor:cursor + 2]; cursor += 2
            if segment == 0:
                ordinal += count; continue
            for _ in range(count):
                cursor += 1
                if segment == 255:
                    cursor += 2; actual_segment = gdi[cursor]; cursor += 1
                else: actual_segment = segment
                entries[ordinal] = (actual_segment, word(cursor)); ordinal += 1; cursor += 2
        segment, entry = entries[128]
        descriptor = ne + word(ne + 34) + (segment - 1) * 8
        offset = word(descriptor) << word(ne + 50); size = word(descriptor + 2) or 65536
        cpu = Uc(UC_ARCH_X86, UC_MODE_16); cpu.mem_map(0, 0x100000)
        cpu.mem_write(0x10000, gdi[offset:offset + size])
        values = [-32768, -32767, -16384, -3, -1, 0, 1, 2, 3, 16384, 32766, 32767]
        rng = random.Random(1)
        cases = list(itertools.product(values, repeat=3)) + [tuple(rng.randrange(-32768, 32768) for _ in range(3)) for _ in range(256)]
        for number, numerator, denominator in cases:
            cpu.reg_write(UC_X86_REG_CS, 0x1000); cpu.reg_write(UC_X86_REG_IP, entry)
            cpu.reg_write(UC_X86_REG_SS, 0x8000); cpu.reg_write(UC_X86_REG_SP, 0xff00); cpu.reg_write(UC_X86_REG_BP, 0x1234)
            cpu.mem_write(0x8ff00, struct.pack('<5H', 0xffff, 0x1000, denominator & 0xffff, numerator & 0xffff, number & 0xffff))
            cpu.emu_start(0x10000 + entry, 0x1ffff, count=100)
            actual = self.managed_step(dict(operation='win16-muldiv', input=dict(number=number, numerator=numerator, denominator=denominator)))
            self.assertEqual(actual, dict(ax=cpu.reg_read(UC_X86_REG_AX), dx=cpu.reg_read(UC_X86_REG_DX)), (number, numerator, denominator))

    def test_transmogrify_monster_native_templates_full_cast(self):
        with gzip.open(ROOT / 'evidence/ghidra/cold-ball-effect-episode-1.json.gz', 'rt') as stream:
            cases = {case['species']: case for case in json.load(stream)['primaryTraces']}
        self.assertEqual(len(cases), 51)
        for species, trace in cases.items():
            with self.subTest(species=species):
                state = dict(trace['before'], records=dict(trace['before']['records']))
                data = bytearray.fromhex(state['data']); data[0x63e + 31 * 12] = 3
                struct.pack_into('<HHH', data, 0x4cfc, 1000, 100, 100); struct.pack_into('<H', data, 0xb6, 0)
                struct.pack_into('<H', data, 0x5ae, 0xffff)
                struct.pack_into('<HH', data, 0x412c, struct.unpack_from('<H', data, 0x482)[0] * 32, struct.unpack_from('<H', data, 0x480)[0] * 32)
                state.update(data=data.hex(), nextHandle=state.get('nextHandle', max(map(int, state['records'])) + 2))
                self.compare(dict(operation='spell-transmogrify', state=state, input=dict(target=trace['target'])),
                    logical_heap_handles=True, allowed_data_differences=range(0x4140, 0x4144))

    def test_transmogrify_health_cleanup_immunity_and_overdraw_match_native(self):
        with gzip.open(ROOT / 'evidence/ghidra/sleep-monster-cast-episode-1.json.gz', 'rt') as stream:
            trace = next(case for case in json.load(stream)['traces'] if any('fall asleep' in text for text in case['texts']))
        cases = [(kind, current, maximum, mana, proceed) for kind, current, maximum, mana, proceed in
                 [('normal', 1, 2, 100, True), ('normal', 0, 32767, 100, True), ('normal', -3, 2, 100, True),
                  ('normal', 32767, 1, 100, True), ('normal', 1, 0, 100, True), ('normal', -32768, -32768, 100, True),
                  ('normal', 10, 10, 0, True), ('normal', 10, 10, 0, False), ('due', 10, 10, 100, True),
                  ('group16', 10, 10, 100, True), ('companion0', 10, 10, 100, True), ('companion1', 10, 10, 100, True),
                  ('inventory', 10, 10, 100, True), ('active', 10, 10, 100, True), ('pending', 10, 10, 100, True), ('both', 10, 10, 100, True),
                  ('stall', 10, 10, 100, True)]]
        for kind, current, maximum, mana, proceed in cases:
            with self.subTest(kind=kind, current=current, maximum=maximum, mana=mana, proceed=proceed):
                state = dict(trace['before'], records=dict(trace['before']['records']))
                data = bytearray.fromhex(state['data']); data[0x63e + 31 * 12] = 3
                struct.pack_into('<HHH', data, 0x4cfc, 1000, 100, mana)
                x, y = trace['target']; index = data[0xce4 + (y * 64 + x) * 3]
                obj = struct.unpack_from('<H', data, 0x4960 + index * 2)[0]
                actor = struct.unpack_from('<H', bytes.fromhex(state['records'][str(obj)]))[0]
                entity = bytearray.fromhex(state['records'][str(actor)])
                struct.pack_into('<hh', entity, 2, current, maximum)
                if kind == 'group16': entity[0] = 16
                if kind.startswith('companion'):
                    entity[0] = 16; entity[1] = 74; data[0x4d37] = int(kind[-1])
                if kind == 'due':
                    for handle, encoded in list(state['records'].items()):
                        raw = bytearray.fromhex(encoded)
                        if len(raw) == 32: struct.pack_into('<I', raw, 14, 0); state['records'][handle] = raw.hex()
                    struct.pack_into('<I', entity, 14, 0)
                state['records'][str(actor)] = entity.hex()
                next_handle = max(map(int, state['records'])) + 2
                old_loot_handles = []
                if kind == 'inventory':
                    name_handle, child_handle, loot_handle = next_handle, next_handle + 2, next_handle + 4
                    state['records'][str(name_handle)] = b'Named loot\0'.hex()
                    child = bytearray(38); child[0] = 1; struct.pack_into('<H', child, 6, name_handle)
                    state['records'][str(child_handle)] = child.hex()
                    loot = bytearray(45); loot[9] = 128
                    struct.pack_into('<HH', loot, 36, 1, 1); struct.pack_into('<H', loot, 43, child_handle)
                    state['records'][str(loot_handle)] = loot.hex()
                    struct.pack_into('<H', entity, 8, loot_handle); state['records'][str(actor)] = entity.hex()
                    old_loot_handles = [name_handle, child_handle, loot_handle]; next_handle += 6
                if kind in ('active', 'pending', 'both', 'stall'):
                    entries = [(2, 0x8d, actor, 11, 13), (3, 15, 0, 0, 0)] if kind in ('pending', 'both') else [(3, 15, 0, 0, 0)]
                    if kind == 'stall': entries = [(2, 0x90, actor, 17, 23)]
                    struct.pack_into('<5H', data, 0x4de0, 0xfffe, 0x8c if kind in ('active', 'both') else 15, actor if kind in ('active', 'both') else 0, 0, 0)
                    struct.pack_into('<H', data, 0x4154, next_handle)
                    state['records'][str(next_handle)] = (struct.pack('<HH', len(entries), len(entries)) + b''.join(struct.pack('<5H', *entry) for entry in entries)).hex()
                    next_handle += 2
                state.update(data=data.hex(), nextHandle=next_handle)
                request = dict(operation='spell-transmogrify', state=state, input=dict(target=trace['target'], proceed=proceed))
                if kind == 'stall':
                    result = self.managed_step(request)
                    self.assertEqual(result['unsupported'], 'Native kill cleanup stalls on a queued type 0x90 effect for this creature.')
                    continue  # Existing native2a66 instructions loop forever; driver checks exact target rollback.
                native, managed = self.compare(request, logical_heap_handles=True, allowed_data_differences=range(0x4140, 0x4144))
                after = bytes.fromhex(native['state']['data'])
                replacement = struct.unpack_from('<H', bytes.fromhex(native['state']['records'][str(obj)]))[0]
                if kind.startswith('companion'):
                    self.assertEqual([(page['mode'], page['page']) for page in native['storyPages']], [(1, 9)] if kind == 'companion0' else [])
                    self.assertEqual(managed['storyPage'], 9 if kind == 'companion0' else None)
                if kind == 'group16' or kind.startswith('companion') or not proceed:
                    self.assertEqual(replacement, actor)
                else:
                    self.assertNotEqual(replacement, actor); self.assertNotIn(str(actor), native['state']['records'])
                    for handle in old_loot_handles: self.assertNotIn(str(handle), native['state']['records'])
                    if current == 0: self.assertEqual(struct.unpack_from('<H', bytes.fromhex(native['state']['records'][str(replacement)]), 2)[0], 1)

    def test_clone_monster_placement_and_failure_lifecycle_match_native(self):
        with gzip.open(ROOT / 'evidence/ghidra/sleep-monster-cast-episode-1.json.gz', 'rt') as stream:
            trace = next(case for case in json.load(stream)['traces'] if any('fall asleep' in text for text in case['texts']))
        for placement, mana, proceed in [*((kind, 100, True) for kind in ('empty', 'none', 'player', 'actor', 'items', 'event', 'full', 'cached', 'edge')), ('empty', 0, True), ('empty', 0, False)]:
            with self.subTest(placement=placement):
                state = dict(trace['before'], records=dict(trace['before']['records']))
                data = bytearray.fromhex(state['data']); data[0x63e + 35 * 12] = 3
                struct.pack_into('<HHH', data, 0x4cfc, 1000, 100, mana)
                x, y = trace['target']; source_cell = 0xce2 + (y * 64 + x) * 3; source_index = data[source_cell + 2]
                next_handle = max(map(int, state['records'])) + 2
                def allocate(raw):
                    nonlocal next_handle
                    handle = next_handle; next_handle += 2; state['records'][str(handle)] = bytes(raw).hex(); return handle
                data[0xce2:0x3ce2] = bytes(0x3000); data[source_cell:source_cell + 3] = bytes((1, 0, source_index))
                data[0x4d1d], data[0x4d1c] = x, y + 1
                data[0xce2 + ((y + 1) * 64 + x) * 3] = 1
                north = 0xce2 + ((y - 1) * 64 + x) * 3
                if placement != 'none': data[north] = 1
                if placement in ('actor', 'player'):
                    data[north + 3] = 1
                    if placement == 'player': data[0x4d1c] = y - 1
                    else:
                        source_handle = struct.unpack_from('<H', data, 0x4960 + source_index * 2)[0]
                        actor = struct.unpack_from('<H', bytes.fromhex(state['records'][str(source_handle)]))[0]
                        entity = bytearray.fromhex(state['records'][str(actor)]); entity[22], entity[23] = y - 1, x
                        other = allocate(entity); struct.pack_into('<H', entity, 28, other); state['records'][str(other)] = entity.hex()
                        slot = next(index for index in range(1, 256) if struct.unpack_from('<H', data, 0x4960 + index * 2)[0] == 0)
                        obj = bytearray(8); struct.pack_into('<H', obj, 0, other)
                        struct.pack_into('<H', data, 0x4960 + slot * 2, allocate(obj)); data[north + 2] = slot
                        roster = struct.unpack_from('<H', data, 0x4eba)[0]; raw = bytes.fromhex(state['records'][str(roster)])
                        count = struct.unpack_from('<H', raw)[0]; grown = bytearray(4 + (count + 1) * 2)
                        struct.pack_into('<HH', grown, 0, count + 1, count + 1); grown[4:4 + count * 2] = raw[4:4 + count * 2]
                        struct.pack_into('<H', grown, 4 + count * 2, other); state['records'][str(roster)] = grown.hex()
                if placement in ('items', 'event'):
                    slot = next(index for index in range(1, 256) if struct.unpack_from('<H', data, 0x4960 + index * 2)[0] == 0)
                    obj = bytearray(8)
                    if placement == 'event': obj[5] = 28
                    else:
                        container = bytearray(45); container[9] = 128; struct.pack_into('<H', container, 38, 1)
                        struct.pack_into('<H', obj, 2, allocate(container))
                    struct.pack_into('<H', data, 0x4960 + slot * 2, allocate(obj)); data[north + 2] = slot
                if placement == 'full':
                    for slot in range(1, 256):
                        if struct.unpack_from('<H', data, 0x4960 + slot * 2)[0] == 0:
                            struct.pack_into('<H', data, 0x4960 + slot * 2, allocate(bytes(8)))
                if placement == 'cached':
                    stale = bytearray(8); struct.pack_into('<H', stale, 0, 0x6130)
                    struct.pack_into('<H', data, 0x4960, allocate(stale))
                if placement == 'edge':
                    struct.pack_into('<H', data, 0x482, x + 1)
                    data[north] = 0; data[north + 3] = 1
                state.update(data=data.hex(), nextHandle=next_handle)
                if placement == 'edge':
                    refused = self.managed_step(dict(operation='spell-clone-monster', state=state, input=dict(target=trace['target'])))
                    self.assertIn('out-of-map native actor coordinate', refused['unsupported'])
                    continue
                before_roster_handle = struct.unpack_from('<H', data, 0x4eba)[0]
                before_count = struct.unpack_from('<H', bytes.fromhex(state['records'][str(before_roster_handle)]))[0]
                native, managed = self.compare(dict(operation='spell-clone-monster', state=state,
                    input=dict(target=trace['target'], proceed=proceed)), logical_heap_handles=True,
                    allowed_data_differences=range(0x4140, 0x4144))
                after = bytes.fromhex(native['state']['data']); roster = struct.unpack_from('<H', after, 0x4eba)[0]
                raw = bytes.fromhex(native['state']['records'][str(roster)])
                self.assertEqual(struct.unpack_from('<H', raw)[0], before_count + (placement != 'none' and proceed))
                if placement != 'none' and proceed:
                    clone = struct.unpack_from('<H', raw, 4 + before_count * 2)[0]; entity = bytes.fromhex(native['state']['records'][str(clone)])
                    if placement == 'full': self.assertEqual(entity[22], 255)
                    else: self.assertEqual((entity[23], entity[22]), (x + (placement in ('actor', 'player')), y - 1))

    def test_clone_monster_all_native_templates_match_full_cast(self):
        with gzip.open(ROOT / 'evidence/ghidra/cold-ball-effect-episode-1.json.gz', 'rt') as stream:
            corpus = json.load(stream)
        species_cases = {case['species']: case for case in corpus['primaryTraces']}
        self.assertEqual(len(species_cases), 51)
        for species, trace in species_cases.items():
            with self.subTest(species=species):
                original = trace['before']; state = dict(original, records=dict(original['records']))
                data = bytearray.fromhex(state['data']); data[0x63e + 35 * 12] = 3
                struct.pack_into('<HHH', data, 0x4cfc, 1000, 100, 100); struct.pack_into('<H', data, 0xb6, 0)
                struct.pack_into('<H', data, 0x5ae, 0xffff)
                struct.pack_into('<HH', data, 0x412c, struct.unpack_from('<H', data, 0x482)[0] * 32, struct.unpack_from('<H', data, 0x480)[0] * 32)
                state.update(data=data.hex(), nextHandle=original.get('nextHandle', max(map(int, state['records'])) + 2))
                native, managed = self.compare(dict(operation='spell-clone-monster', state=state, input=dict(target=trace['target'])),
                    logical_heap_handles=True, allowed_data_differences=range(0x4140, 0x4144))
                before_roster = struct.unpack_from('<H', data, 0x4eba)[0]
                before_count = struct.unpack_from('<H', bytes.fromhex(state['records'][str(before_roster)]))[0]
                after_data = bytes.fromhex(native['state']['data']); roster = struct.unpack_from('<H', after_data, 0x4eba)[0]
                after_roster = bytes.fromhex(native['state']['records'][str(roster)])
                self.assertEqual(struct.unpack_from('<H', after_roster)[0], before_count + 1)
                clone = struct.unpack_from('<H', after_roster, 4 + before_count * 2)[0]
                self.assertEqual(bytes.fromhex(native['state']['records'][str(clone)])[1], species)

    def test_teleport_away_due_turns_and_visibility_match_native(self):
        with gzip.open(ROOT / 'analysis/recovery/episode-1-global-cache-arena-regression.json.gz', 'rt') as stream:
            original = json.load(stream)['state']
        data = bytes.fromhex(original['data']); origin = (data[0x4d1d], data[0x4d1c]); targets = []
        for y in range(struct.unpack_from('<H', data, 0x480)[0]):
            for x in range(struct.unpack_from('<H', data, 0x482)[0]):
                index = data[0xce2 + (y * 64 + x) * 3 + 2]
                if index:
                    obj = struct.unpack_from('<H', data, 0x4960 + index * 2)[0]
                    actor = struct.unpack_from('<H', bytes.fromhex(original['records'][str(obj)]))[0]
                    if actor: targets.append(((x, y), actor))
        target, actor = min(targets, key=lambda pair: max(abs(pair[0][0] - origin[0]), abs(pair[0][1] - origin[1])))
        for visible in (0, 1):
            for mana, proceed in ((100, True), (0, True), (0, False)):
                with self.subTest(visible=visible, mana=mana, proceed=proceed):
                    state = dict(original, records=dict(original['records']))
                    data = bytearray.fromhex(state['data']); data[0x63e + 34 * 12] = 3
                    struct.pack_into('<HHH', data, 0x4cfc, 1000, 100, mana)
                    struct.pack_into('<H', data, 0x3d84, 0); struct.pack_into('<H', data, 0x4be8, 0)
                    struct.pack_into('<HH', data, 0x412c, 2048, 2048)
                    entity = bytearray.fromhex(state['records'][str(actor)]); entity[11] = (entity[11] & 0xfe) | visible
                    state['records'][str(actor)] = entity.hex(); state['data'] = data.hex()
                    native, managed = self.compare(dict(operation='spell-teleport-away', state=state,
                        input=dict(target=list(target), proceed=proceed)), logical_heap_handles=True,
                        allowed_data_differences=range(0x4140, 0x4144))

    def test_teleport_away_full_cast_lifecycle_matches_native(self):
        with gzip.open(ROOT / 'evidence/ghidra/sleep-monster-cast-episode-1.json.gz', 'rt') as stream:
            trace = next(case for case in json.load(stream)['traces'] if any('fall asleep' in text for text in case['texts']))
        for source_contents, destination_kind, mana, proceed in ((False, 'empty', 100, True), (True, 'empty', 100, True),
                (False, 'items', 100, True), (False, 'event', 100, True), (False, 'actor', 100, True),
                (False, 'same', 100, True), (False, 'door', 100, True), (True, 'full', 100, True), (True, 'cached', 100, True), (False, 'empty', 0, True), (False, 'empty', 0, False)):
            with self.subTest(contents=source_contents, destination=destination_kind, mana=mana, proceed=proceed):
                state = dict(trace['before'], records=dict(trace['before']['records']))
                data = bytearray.fromhex(state['data']); data[0x63e + 34 * 12] = 3
                struct.pack_into('<HHH', data, 0x4cfc, 1000, 100, mana)
                x, y = trace['target']; source_cell = 0xce2 + (y * 64 + x) * 3; index = data[source_cell + 2]
                object_handle = struct.unpack_from('<H', data, 0x4960 + index * 2)[0]
                source_object = bytearray.fromhex(state['records'][str(object_handle)])
                actor = struct.unpack_from('<H', source_object)[0]
                next_handle = max(map(int, state['records'])) + 2
                def allocate(raw):
                    nonlocal next_handle
                    handle = next_handle; next_handle += 2; state['records'][str(handle)] = bytes(raw).hex(); return handle
                def contents():
                    item = bytearray(22); item[0:2] = bytes((9, 0)); child = allocate(item)
                    container = bytearray(45); container[9] = 128
                    struct.pack_into('<HH', container, 36, 1, 1); struct.pack_into('<H', container, 43, child)
                    return allocate(container)
                if source_contents: struct.pack_into('<H', source_object, 2, contents())
                state['records'][str(object_handle)] = source_object.hex()
                data[0x4d1d], data[0x4d1c] = x, y + 1
                data[0xce2:0x3ce2] = bytes(0x3000)
                data[source_cell:source_cell + 3] = bytes((1, 0, index))
                data[0xce2 + (data[0x4d1c] * 64 + data[0x4d1d]) * 3] = 1
                destination = (2, 35); cell = 0xce2 + (destination[1] * 64 + destination[0]) * 3
                if destination_kind != 'same':
                    data[cell] = 16 if destination_kind == 'door' else 1
                    if destination_kind in ('items', 'event', 'actor'):
                        slot = next(i for i in range(1, 256) if struct.unpack_from('<H', data, 0x4960 + i * 2)[0] == 0)
                        obj = bytearray(8)
                        if destination_kind == 'items': struct.pack_into('<H', obj, 2, contents())
                        elif destination_kind == 'event': obj[5] = 28
                        else:
                            other = bytearray.fromhex(state['records'][str(actor)])
                            other[22], other[23] = destination[1], destination[0]
                            other_handle = allocate(other); struct.pack_into('<H', other, 28, other_handle)
                            state['records'][str(other_handle)] = other.hex(); struct.pack_into('<H', obj, 0, other_handle)
                            roster = struct.unpack_from('<H', data, 0x4eba)[0]
                            old_roster = bytes.fromhex(state['records'][str(roster)]); count = struct.unpack_from('<H', old_roster)[0]
                            raw = bytearray(4 + (count + 1) * 2); struct.pack_into('<HH', raw, 0, count + 1, count + 1)
                            raw[4:4 + count * 2] = old_roster[4:4 + count * 2]; struct.pack_into('<H', raw, 4 + count * 2, other_handle)
                            state['records'][str(roster)] = raw.hex()
                        struct.pack_into('<H', data, 0x4960 + slot * 2, allocate(obj)); data[cell + 2] = slot
                if destination_kind == 'same': data[0x4d1c] = y + 1
                if destination_kind == 'full':
                    for slot in range(1, 256):
                        if struct.unpack_from('<H', data, 0x4960 + slot * 2)[0] == 0:
                            struct.pack_into('<H', data, 0x4960 + slot * 2, allocate(bytes(8)))
                if destination_kind == 'cached': struct.pack_into('<H', data, 0x4960, allocate(bytes(8)))
                state.update(data=data.hex(), nextHandle=next_handle)
                native, managed = self.compare(dict(operation='spell-teleport-away', state=state,
                    input=dict(target=trace['target'], proceed=proceed)), logical_heap_handles=True,
                    allowed_data_differences=range(0x4140, 0x4144))
                if proceed:
                    after_actor = bytes.fromhex(native['state']['records'][str(actor)])
                    actual = (after_actor[23], after_actor[22])
                    if destination_kind in ('empty', 'items', 'event', 'cached', 'actor'): self.assertEqual(actual, destination)
                    elif destination_kind in ('same', 'full'): self.assertEqual(actual, tuple(trace['target']))
                    if destination_kind == 'same':
                        next_state = dict(native['state'])
                        staged = bytearray.fromhex(next_state['data']); staged[0x63e + 32 * 12] = 3
                        area = struct.unpack_from('<H', staged, 0x96)[0]
                        struct.pack_into('<HH', staged, 0x3d86 + area * 36, 2, 1)
                        next_state['data'] = staged.hex()
                        refused_state = dict(next_state, records=dict(next_state['records']))
                        full_data = bytearray(staged); free_next = refused_state['nextHandle']
                        for slot in range(1, 256):
                            if struct.unpack_from('<H', full_data, 0x4960 + slot * 2)[0] == 0:
                                struct.pack_into('<H', full_data, 0x4960 + slot * 2, free_next)
                                refused_state['records'][str(free_next)] = bytes(8).hex(); free_next += 2
                        refused_state.update(data=full_data.hex(), nextHandle=free_next)
                        refused = self.managed_step(dict(operation='spell-immediate', state=refused_state, input=dict(index=32)))
                        self.assertIn('stack provenance', refused['unsupported'])
                        self.assertEqual(refused['state']['data'], refused_state['data'])
                        self.assertEqual(refused['state']['records'], refused_state['records'])
                        self.assertEqual(refused['state']['nextHandle'], refused_state['nextHandle'])
                        self.assertEqual(refused['state'].get('levelCaches', {'memory': {}, 'disk': {}}), refused_state.get('levelCaches', {'memory': {}, 'disk': {}}))
                        self.assertEqual(refused['randomDraws'], [])
                        second_native, second_managed = self.compare(dict(operation='spell-immediate', state=next_state, input=dict(index=32)),
                            logical_heap_handles=True, allowed_data_differences=range(0x4140, 0x4144))
                        after_data = bytes.fromhex(second_native['state']['data'])
                        new_index = after_data[source_cell + 2]
                        self.assertNotEqual(new_index, 0)
                        new_handle = struct.unpack_from('<H', after_data, 0x4960 + new_index * 2)[0]
                        self.assertEqual(struct.unpack_from('<H', bytes.fromhex(second_native['state']['records'][str(new_handle)]))[0], actor)

    def test_create_traps_slot_exhaustion_and_cached_free_handle(self):
        with gzip.open(ROOT / 'analysis/recovery/episode-1-global-cache-arena-regression.json.gz', 'rt') as stream:
            original = json.load(stream)['state']
        for free_slots, cached_handle in ((0, False), (1, False), (2, False), (8, True)):
            with self.subTest(free_slots=free_slots, cached_handle=cached_handle):
                state = dict(original, records=dict(original['records']))
                data = bytearray.fromhex(state['data']); data[0x63e + 32 * 12] = 3
                struct.pack_into('<HHH', data, 0x4cfc, 1000, 100, 100)
                next_handle = state['nextHandle']
                vacant = [index for index in range(1, 256) if struct.unpack_from('<H', data, 0x4960 + index * 2)[0] == 0]
                for index in vacant[free_slots:]:
                    struct.pack_into('<H', data, 0x4960 + index * 2, next_handle)
                    state['records'][str(next_handle)] = bytes(8).hex(); next_handle += 2
                if cached_handle:
                    struct.pack_into('<H', data, 0x4960, next_handle)
                    state['records'][str(next_handle)] = bytes(8).hex(); next_handle += 2
                x, y = data[0x4d1d], data[0x4d1c]
                for dx, dy in ((0,-1),(1,-1),(1,0),(1,1),(0,1),(-1,1),(-1,0),(-1,-1)):
                    cell = 0xce2 + ((y + dy) * 64 + x + dx) * 3
                    if data[cell + 2] == 0: data[cell] = 1
                state.update(data=data.hex(), nextHandle=next_handle)
                request = dict(operation='spell-immediate', state=state, input=dict(index=32))
                if free_slots == 0:
                    managed = self.managed_step(request)
                    self.assertIn('stack provenance', managed['unsupported'])
                    self.assertEqual(managed['state'], state)
                    self.assertEqual(managed['randomDraws'], [])
                else:
                    self.compare(request, logical_heap_handles=True, allowed_data_differences=range(0x4140, 0x4144))

    def test_queued_trapdoor_multidraw_preflight_does_not_emit_random_prefix(self):
        # Synthesized ordinary trap on the existing original-produced level arena.
        # Seeds exercise two native destination draws (offset2 and offset3), not
        # acceptance-state matching or a production seed/position admission.
        with gzip.open(ROOT/'analysis/recovery/episode-1-global-cache-arena-regression.json.gz','rt') as stream:
            original=json.load(stream)['state']
        for seed,destination in ((31096,18),(31092,19)):
            with self.subTest(seed=seed,destination=destination):
                state=dict(original,records=dict(original['records']))
                data=bytearray.fromhex(state['data']);x,y=data[0x4d1d],data[0x4d1c]
                self.assertEqual(struct.unpack_from('<H',data,0x96)[0],16)
                cell=0xce2+((y+1)*64+x)*3
                self.assertEqual(data[cell+2],0)
                index=next(i for i in range(1,256) if struct.unpack_from('<H',data,0x4960+i*2)[0]==0)
                handle=state['nextHandle'];state['nextHandle']+=2
                state['records'][str(handle)]=bytes((0,0,0,0,11,0,0,0)).hex()
                struct.pack_into('<H',data,0x4960+index*2,handle)
                data[cell:cell+3]=bytes((34,3,index))
                struct.pack_into('<I',data,0x4eb2,seed)
                state['data']=data.hex()
                native,managed=self.compare(dict(operation='queued-movement',state=state,
                    input=dict(action=5,localDateTime='1993-08-07T14:22:09+00:00')),
                    logical_heap_handles=True,split_multiline_messages=True,
                    normalize_bitmap_handles=True,normalize_actor_refresh=True)
                self.assertEqual(struct.unpack_from('<H',bytes.fromhex(native['state']['data']),0x96)[0],destination)
                self.assertEqual([draw['bound'] for draw in native['randomDraws'][:2]],[2,2])
                self.assertEqual(native['randomDraws'],managed['randomDraws'])

    def test_create_traps_trapdoor_override_and_storage_edges_match_native(self):
        with gzip.open(ROOT / 'analysis/recovery/episode-1-global-cache-arena-regression.json.gz', 'rt') as stream:
            original = json.load(stream)['state']
        for area, origin in ((6, (4, 31)), (20, (4, 31)), (16, (4, 31)), (16, (0, 0)), (16, (63, 63))):
            with self.subTest(area=area, origin=origin):
                state = dict(original, records=dict(original['records']))
                data = bytearray.fromhex(state['data']); data[0x63e + 32 * 12] = 3
                struct.pack_into('<HHH', data, 0x4cfc, 1000, 100, 100)
                struct.pack_into('<H', data, 0x96, area); struct.pack_into('<HH', data, 0x3d86 + area * 36, 2, 1)
                struct.pack_into('<HH', data, 0x480, 64, 64)
                data[0x4d1d], data[0x4d1c] = origin
                data[0x50a:0x522] = bytes(24); data[0x50a + 11] = 1
                cells = []
                for dx, dy in ((0,-1),(1,-1),(1,0),(1,1),(0,1),(-1,1),(-1,0),(-1,-1)):
                    cell = (0xce2 + ((origin[1] + dy) * 64 + origin[0] + dx) * 3) & 65535
                    if data[(cell + 2) & 65535] == 0:
                        data[cell] = 1; cells.append(cell)
                state['data'] = data.hex()
                native, managed = self.compare(dict(operation='spell-immediate', state=state, input=dict(index=32)),
                    logical_heap_handles=True, allowed_data_differences=range(0x4140, 0x4144))
                after = bytes.fromhex(native['state']['data'])
                for cell in cells:
                    index = after[(cell + 2) & 65535]
                    if index:
                        handle = struct.unpack_from('<H', after, 0x4960 + index * 2)[0]
                        self.assertEqual(bytes.fromhex(native['state']['records'][str(handle)])[4] & 127, 3 if area in (6, 20) else 11)

    def test_create_traps_full_cast_matches_native(self):
        with gzip.open(ROOT / 'analysis/recovery/episode-1-global-cache-arena-regression.json.gz', 'rt') as stream:
            original = json.load(stream)['state']
        for area, kind, terrain, mana, proceed in ((16, 2, 1, 100, True), (16, 2, 2, 100, True),
                (16, 2, 0, 100, True), (16, 3, 1, 100, True), (6, 2, 1, 100, True),
                (20, 2, 2, 100, True), (16, 2, 1, 0, True), (16, 2, 1, 0, False)):
            with self.subTest(area=area, kind=kind, terrain=terrain, mana=mana, proceed=proceed):
                state = dict(original, records=dict(original['records']))
                data = bytearray.fromhex(state['data']); data[0x63e + 32 * 12] = 3
                struct.pack_into('<HHH', data, 0x4cfc, 1000, 100, mana)
                struct.pack_into('<H', data, 0x96, area); struct.pack_into('<H', data, 0x3d86 + area * 36, kind)
                x, y = data[0x4d1d], data[0x4d1c]
                for dx, dy in ((0,-1),(1,-1),(1,0),(1,1),(0,1),(-1,1),(-1,0),(-1,-1)):
                    cell = 0xce2 + ((y + dy) * 64 + x + dx) * 3
                    if data[cell + 2] == 0: data[cell] = terrain
                state['data'] = data.hex()
                native, managed = self.compare(dict(operation='spell-immediate', state=state, input=dict(index=32, proceed=proceed)),
                    logical_heap_handles=True, allowed_data_differences=range(0x4140, 0x4144))

    def test_area_ball_due_creatures_and_overdraw_match_native(self):
        with gzip.open(ROOT / 'analysis/recovery/episode-1-global-cache-arena-regression.json.gz', 'rt') as stream:
            original = json.load(stream)['state']
        data = bytes.fromhex(original['data']); origin = (data[0x4d1d], data[0x4d1c])
        targets = []
        for y in range(struct.unpack_from('<H', data, 0x480)[0]):
            for x in range(struct.unpack_from('<H', data, 0x482)[0]):
                index = data[0xce2 + (y * 64 + x) * 3 + 2]
                if index:
                    handle = struct.unpack_from('<H', data, 0x4960 + index * 2)[0]
                    if struct.unpack_from('<H', bytes.fromhex(original['records'][str(handle)]))[0]: targets.append((x, y))
        target = min(targets, key=lambda p: max(abs(p[0] - origin[0]), abs(p[1] - origin[1])))
        for spell, operation in ((28, 'spell-fireball'), (29, 'spell-ball-lightning')):
            for mana, proceed in ((100, True), (0, True), (0, False)):
                with self.subTest(spell=spell, mana=mana, proceed=proceed):
                    data = bytearray.fromhex(original['data']); data[0x63e + spell * 12] = 3
                    struct.pack_into('<HHH', data, 0x4cfc, 1000, 100, mana); struct.pack_into('<H', data, 0xb6, 0)
                    struct.pack_into('<H', data, 0x3d84, 0)
                    struct.pack_into('<H', data, 0x4be8, 0)
                    width = struct.unpack_from('<H', data, 0x482)[0]; height = struct.unpack_from('<H', data, 0x480)[0]
                    struct.pack_into('<HH', data, 0x412c, width * 32, height * 32)
                    state = dict(original, data=data.hex())
                    native, managed = self.compare(dict(operation=operation, state=state, input=dict(target=list(target), proceed=proceed)),
                        logical_heap_handles=True, allowed_data_differences=range(0x4140, 0x4144))
                    if proceed: self.assertGreater(len(native['randomDraws']), 0)

    def test_area_ball_player_resistance_door_and_animation_match_native(self):
        with gzip.open(ROOT / 'evidence/ghidra/cold-ball-effect-episode-1.json.gz', 'rt') as stream:
            corpus = json.load(stream)
        splash = next(trace for trace in corpus['traces'] if trace['kind'] == 'player-splash')
        for spell, operation, resistance_slot in ((13, 'spell-cold-ball', 1), (28, 'spell-fireball', 0), (29, 'spell-ball-lightning', 2)):
            for resistance, health, animation, door in ((-2, 100, 0, False), (0, 1, 0, False), (2, 100, 0, False),
                                                       (16, 100, 0, False), (0, 100, 1, False), (0, 100, 0, True)):
                with self.subTest(spell=spell, resistance=resistance, health=health, animation=animation, door=door):
                    state = dict(splash['before'], records=dict(splash['before']['records']))
                    data = bytearray.fromhex(state['data']); data[0x63e + spell * 12] = 3
                    struct.pack_into('<HHH', data, 0x4cfc, health, 100, 100)
                    struct.pack_into('<h', data, 0x4918 + resistance_slot * 2, resistance)
                    struct.pack_into('<H', data, 0x5ae, 0xffff); struct.pack_into('<H', data, 0xb6, animation)
                    struct.pack_into('<HH', data, 0x412c, struct.unpack_from('<H', data, 0x482)[0] * 32, struct.unpack_from('<H', data, 0x480)[0] * 32)
                    if door:
                        x, y = splash['target']; cell = 0xce2 + (y * 64 + x) * 3
                        data[cell] = 16; data[cell + 2] = 0
                    state.update(data=data.hex(), nextHandle=max(map(int, state['records'])) + 2)
                    native, managed = self.compare(dict(operation=operation, state=state,
                        input=dict(target=splash['target'], realTimeAnimation=bool(animation), animationClockCentiseconds=list(range(0, 102400, 100)))),
                        logical_heap_handles=True, allowed_data_differences=range(0x4140, 0x4144))

    def test_fireball_and_ball_lightning_full_casts_match_native(self):
        with gzip.open(ROOT / 'evidence/ghidra/cold-ball-effect-episode-1.json.gz', 'rt') as stream:
            corpus = json.load(stream)
        for spell, operation in ((28, 'spell-fireball'), (29, 'spell-ball-lightning')):
            for ordinal, trace in enumerate(corpus['traces'] + corpus['primaryTraces']):
                with self.subTest(spell=spell, ordinal=ordinal):
                    original = trace['before']; state = dict(original, records=dict(original['records']))
                    data = bytearray.fromhex(state['data']); data[0x63e + spell * 12] = 3
                    struct.pack_into('<HH', data, 0x4cfe, 100, 100)
                    struct.pack_into('<H', data, 0x5ae, 0xffff); struct.pack_into('<H', data, 0xb6, 0)
                    struct.pack_into('<HH', data, 0x412c, struct.unpack_from('<H', data, 0x482)[0] * 32, struct.unpack_from('<H', data, 0x480)[0] * 32)
                    state.update(data=data.hex(), nextHandle=original.get('nextHandle', max(map(int, state['records'])) + 2))
                    native, managed = self.compare(dict(operation=operation, state=state, input=dict(target=trace['target'])),
                        logical_heap_handles=True, allowed_data_differences=range(0x4140, 0x4144))

    def test_shipped_slow_monster_immunity_branch_has_no_template_producer(self):
        env = turn_driver.runpy.run_path(str(ROOT / 'analysis/native_episode_one.py'))
        selection = env['segments'][19]['original']; species = env['segments'][18]['original']
        count = struct.unpack_from('<H', selection, 0x99c + 32)[0] + struct.unpack_from('<H', selection, 0x276 + 32)[0]
        templates = [index for index in range(count) if struct.unpack_from('<H', selection, 0xa96 + index * 2)[0]]
        self.assertEqual(len(templates), 51)
        self.assertEqual([index for index in templates if struct.unpack_from('<H', species, 0xc9 + index * 18)[0] & 1], [])

    def test_slow_monster_full_cast_and_expiry_match_native(self):
        with gzip.open(ROOT / 'evidence/ghidra/sleep-monster-cast-episode-1.json.gz', 'rt') as stream:
            trace = next(case for case in json.load(stream)['traces'] if any('fall asleep' in text for text in case['texts']))
        for speed, species, counter, remaining, mana, proceed in (
                (0, 54, 0, 0, 100, True), (205, 54, 255, 5, 100, True),
                (206, 54, 0, 10, 100, True), (255, 54, 255, 20, 100, True),
                (100, 54, 0, 20, 0, True), (100, 54, 0, 0, 0, False)):
            with self.subTest(speed=speed, species=species, remaining=remaining, mana=mana, proceed=proceed):
                state = dict(trace['before'], records=dict(trace['before']['records']))
                data = bytearray.fromhex(state['data']); data[0x63e + 24 * 12] = 3
                struct.pack_into('<HHH', data, 0x4cfc, 1000, 100, mana)
                x, y = trace['target']; index = data[0xce2 + (y * 64 + x) * 3 + 2]
                obj = struct.unpack_from('<H', data, 0x4960 + index * 2)[0]
                actor = struct.unpack_from('<H', bytes.fromhex(state['records'][str(obj)]))[0]
                entity = bytearray.fromhex(state['records'][str(actor)])
                entity[1] = species; entity[7] = speed; entity[26] = counter; entity[27] = 0xaa
                state['records'][str(actor)] = entity.hex()
                struct.pack_into('<5H', data, 0x4de0, remaining, 15, 0, 0, 0)
                state.update(data=data.hex(), nextHandle=max(map(int, state['records'])) + 2)
                native, managed = self.compare(dict(operation='spell-slow-monster', state=state,
                    input=dict(target=trace['target'], proceed=proceed)), logical_heap_handles=True,
                    allowed_data_differences=range(0x4140, 0x4144))
                if proceed and mana:
                    native, managed = self.compare(dict(operation='turn', state=native['state'], input=dict(elapsed=2000, stop=False)),
                        logical_heap_handles=True, allowed_data_differences=range(0x4140, 0x4144))

    def test_slow_haste_simultaneous_queue_ties_and_growth_match_native(self):
        with gzip.open(ROOT / 'evidence/ghidra/sleep-monster-cast-episode-1.json.gz', 'rt') as stream:
            trace = next(case for case in json.load(stream)['traces'] if any('fall asleep' in text for text in case['texts']))
        for order in ((24, 33, 24, 33, 24, 33), (33, 24, 33, 24, 33, 24)):
            with self.subTest(order=order):
                state = dict(trace['before'], records=dict(trace['before']['records']))
                data = bytearray.fromhex(state['data']); data[0x63e + 24 * 12] = 3; data[0x63e + 33 * 12] = 3
                struct.pack_into('<HHH', data, 0x4cfc, 1000, 100, 100)
                x, y = trace['target']; index = data[0xce2 + (y * 64 + x) * 3 + 2]
                obj = struct.unpack_from('<H', data, 0x4960 + index * 2)[0]
                actor = struct.unpack_from('<H', bytes.fromhex(state['records'][str(obj)]))[0]
                entity = bytearray.fromhex(state['records'][str(actor)]); entity[6] = entity[7] = 10
                state['records'][str(actor)] = entity.hex()
                state.update(data=data.hex(), nextHandle=max(map(int, state['records'])) + 2)
                for spell in order:
                    native, managed = self.compare(dict(operation='spell-slow-monster' if spell == 24 else 'spell-haste-monster',
                        state=state, input=dict(target=trace['target'])), logical_heap_handles=True,
                        allowed_data_differences=range(0x4140, 0x4144))
                    state = native['state']
                queue_handle = struct.unpack_from('<H', bytes.fromhex(state['data']), 0x4154)[0]
                self.assertNotEqual(queue_handle, 0)
                queue = bytes.fromhex(state['records'][str(queue_handle)])
                self.assertEqual(struct.unpack_from('<H', queue, 2)[0], 5)
                native, managed = self.compare(dict(operation='turn', state=state, input=dict(elapsed=2000, stop=False)),
                    logical_heap_handles=True, allowed_data_differences=range(0x4140, 0x4144))

    def test_haste_monster_full_cast_and_expiry_match_native(self):
        with gzip.open(ROOT / 'evidence/ghidra/sleep-monster-cast-episode-1.json.gz', 'rt') as stream:
            trace = next(case for case in json.load(stream)['traces'] if any('fall asleep' in text for text in case['texts']))
        for speed, species, counter, remaining, mana, proceed in (
                (0, 54, 0, 0, 100, True), (205, 54, 255, 5, 100, True),
                (206, 54, 0, 10, 100, True), (255, 54, 255, 20, 100, True),
                (100, 54, 0, 20, 0, True), (100, 54, 0, 0, 0, False)):
            with self.subTest(speed=speed, species=species, remaining=remaining, mana=mana, proceed=proceed):
                state = dict(trace['before'], records=dict(trace['before']['records']))
                data = bytearray.fromhex(state['data']); data[0x63e + 33 * 12] = 3
                struct.pack_into('<HHH', data, 0x4cfc, 1000, 100, mana)
                x, y = trace['target']; index = data[0xce2 + (y * 64 + x) * 3 + 2]
                obj = struct.unpack_from('<H', data, 0x4960 + index * 2)[0]
                actor = struct.unpack_from('<H', bytes.fromhex(state['records'][str(obj)]))[0]
                entity = bytearray.fromhex(state['records'][str(actor)])
                entity[1] = species; entity[6] = speed; entity[26] = counter; entity[27] = 0xaa
                state['records'][str(actor)] = entity.hex()
                struct.pack_into('<5H', data, 0x4de0, remaining, 15, 0, 0, 0)
                state.update(data=data.hex(), nextHandle=max(map(int, state['records'])) + 2)
                native, managed = self.compare(dict(operation='spell-haste-monster', state=state,
                    input=dict(target=trace['target'], proceed=proceed)), logical_heap_handles=True,
                    allowed_data_differences=range(0x4140, 0x4144))
                if proceed and mana:
                    native, managed = self.compare(dict(operation='turn', state=native['state'], input=dict(elapsed=2000, stop=False)),
                        logical_heap_handles=True, allowed_data_differences=range(0x4140, 0x4144))

    def test_sleep_monster_immune_companion_story_matches_native(self):
        with gzip.open(ROOT / 'evidence/ghidra/sleep-monster-cast-episode-1.json.gz', 'rt') as stream:
            traces = json.load(stream)['traces']
        trace = next(case for case in traces if any('fall asleep' in text for text in case['texts']))
        for species, seen, flags in ((74, 0, 0), (74, 1, 0), (74, 255, 0), (74, 0, 5), (74, 1, 5)):
            with self.subTest(species=species, seen=seen, flags=flags):
                state = dict(trace['before'], records=dict(trace['before']['records']))
                data = bytearray.fromhex(state['data'])
                x, y = trace['target']
                index = data[0xce2 + (y * 64 + x) * 3 + 2]
                object_handle = struct.unpack_from('<H', data, 0x4960 + index * 2)[0]
                actor = struct.unpack_from('<H', bytes.fromhex(state['records'][str(object_handle)]))[0]
                entity = bytearray.fromhex(state['records'][str(actor)]); entity[1] = species; entity[10] = flags
                state['records'][str(actor)] = entity.hex()
                struct.pack_into('<HH', data, 0x4cfe, 100, 100); data[0x4d37] = seen
                state.update(data=data.hex(), nextHandle=max(map(int, state['records'])) + 2)
                native, managed = self.compare(dict(operation='spell-sleep-monster', state=state,
                    input=dict(target=trace['target'])), logical_heap_handles=True,
                    allowed_data_differences=range(0x4140, 0x4144))
                self.assertEqual([(page['mode'], page['page']) for page in native['storyPages']], [(1, 9)] if seen == 0 else [])
                self.assertEqual(managed['storyPage'], 9 if seen == 0 else None)
                self.assertEqual(bytes.fromhex(managed['state']['data'])[0x4d37], seen or 1)

    def test_sleep_monster_cast_overlapping_world_effect_matches_native(self):
        with gzip.open(ROOT / 'evidence/ghidra/sleep-monster-cast-episode-1.json.gz', 'rt') as stream:
            traces = json.load(stream)['traces']
        trace = next(case for case in traces if any('fall asleep' in text for text in case['texts']))
        for remaining in (5, 10, 20):
            for count, capacity in ((0, 0), (0, 1), (1, 1), (3, 5), (5, 5)):
                with self.subTest(remaining=remaining, count=count, capacity=capacity):
                    state = dict(trace['before'], records=dict(trace['before']['records']))
                    data = bytearray.fromhex(state['data'])
                    struct.pack_into('<5H', data, 0x4de0, remaining, 15, 0, 0, 0)
                    struct.pack_into('<HH', data, 0x4cfe, 100, 100)
                    handle = max(map(int, state['records'])) + 2
                    struct.pack_into('<H', data, 0x4154, handle if capacity else 0)
                    if capacity:
                        raw = bytearray(4 + capacity * 10)
                        struct.pack_into('<HH', raw, 0, count, capacity)
                        for index in range(count):
                            struct.pack_into('<5H', raw, 4 + index * 10, 5, 15, index, 0, 0)
                        state['records'][str(handle)] = raw.hex()
                    state.update(data=data.hex(), nextHandle=handle + 2)
                    native, managed = self.compare(dict(operation='spell-sleep-monster', state=state,
                        input=dict(target=trace['target'])), logical_heap_handles=True,
                        allowed_data_differences=range(0x4140, 0x4144))
                    self.assertIn('You see the Goblin fall asleep!', native['messages'])
                    self.assertEqual(native['randomDraws'], [])

    def test_world_sleep_effect_insertion_matches_native_queue_order_and_growth(self):
        for remaining in (0, 5, 10, 20):
            for count, capacity in ((0, 0), (0, 1), (1, 1), (3, 5), (5, 5)):
                with self.subTest(remaining=remaining, count=count, capacity=capacity):
                    state = dict(self.traces[0]['before'])
                    state['records'] = dict(state['records'])
                    data = bytearray.fromhex(state['data'])
                    struct.pack_into('<5H', data, 0x4de0, remaining, 15, 0, 0, 0)
                    handle = max(map(int, state['records']), default=0x5ffe) + 2
                    struct.pack_into('<H', data, 0x4154, handle if capacity else 0)
                    if capacity:
                        raw = bytearray(4 + capacity * 10)
                        struct.pack_into('<HH', raw, 0, count, capacity)
                        for index in range(count):
                            struct.pack_into('<5H', raw, 4 + index * 10, 5, 15, index, 0, 0)
                        state['records'][str(handle)] = raw.hex()
                    state.update(data=data.hex(), nextHandle=handle + 2)
                    native, managed = self.compare(dict(operation='queue-effect-insert', state=state,
                        input=dict(queue='world', duration=10, type=0x8c, parameter=0, arg0=0, arg1=0)))
                    self.assertEqual(native['result'], 1)
                    self.assertEqual(native['randomDraws'], [])

    def test_scheduled_equipment_callbacks_insert_native_expiry_records(self):
        for effect_type, duration in ((25, 120), (26, 360), (25, 0x7fff), (26, 0xffff)):
            for current_remaining in (0, 200, 700):
                with self.subTest(effect_type=effect_type, duration=duration, current=current_remaining):
                    state = dict(self.traces[0]['before'])
                    state['records'] = dict(state['records'])
                    data = bytearray.fromhex(state['data'])
                    if current_remaining:
                        struct.pack_into('<5H', data, 0x4e1e, current_remaining, 15, 0, 0, 0)
                    else:
                        struct.pack_into('<5H', data, 0x4e1e, 0, 0, 0, 0, 0)
                    struct.pack_into('<H', data, 0x4ce6, 0)
                    state['data'] = data.hex()
                    request = dict(operation='queue-effect-insert', state=state,
                        input=dict(duration=duration, type=effect_type, parameter=0x9876, arg0=0x1234, arg1=0xabcd))
                    native, _ = self.compare(request)
                    self.assertEqual(native['result'], 1)

    def test_mixed_timed_queue_preserves_native_tick_order(self):
        for pointer, elapsed in ((0x506, 10), (0x504, 1200)):
            state = dict(self.traces[0]['before'])
            state['records'] = dict(state['records'])
            data = bytearray.fromhex(state['data'])
            handle = state['nextHandle']
            state['nextHandle'] += 2
            struct.pack_into('<H', data, pointer, handle)
            struct.pack_into('<h', data, 0x4cfc, 17)
            state['records'][str(handle)] = (struct.pack('<HH', 3, 3) +
                struct.pack('<5H', 1, 0x90, 0xffff, 0x1234, 0xabcd) +
                struct.pack('<5H', 2, 0x20, 1, 0, 0) +
                struct.pack('<5H', 4, 0x20, 3, 0, 0)).hex()
            state['data'] = data.hex()
            self.compare(dict(state=state, input=dict(elapsed=elapsed, stop=False)))

    def test_fast_and_slow_timed_queues_advance_in_one_calendar_pass(self):
        state = dict(self.traces[0]['before'])
        state['records'] = dict(state['records'])
        data = bytearray.fromhex(state['data'])
        slow, fast = state['nextHandle'], state['nextHandle'] + 2
        state['nextHandle'] += 4
        struct.pack_into('<HH', data, 0x504, slow, fast)
        data[0x4c57], data[0x4c58] = 4, 9
        struct.pack_into('<h', data, 0x4cfc, 17)
        for handle, duration in ((slow, 1), (fast, 1)):
            state['records'][str(handle)] = (struct.pack('<HH', 1, 1) +
                struct.pack('<5H', duration, 0x20, 1, 0, 0)).hex()
        state['data'] = data.hex()
        self.compare(dict(state=state, input=dict(elapsed=600, stop=False)))

    def test_empty_actor_registry_near_wrap_stops_on_nearby_activity(self):
        state = dict(self.traces[0]['before'])
        state['records'] = dict(state['records'])
        data = bytearray.fromhex(state['data'])
        registry = struct.unpack_from('<H', data, 0x4eba)[0]
        self.assertNotEqual(registry, 0)
        roster = bytearray.fromhex(state['records'][str(registry)])
        struct.pack_into('<H', roster, 0, 0)
        state['records'][str(registry)] = roster.hex()
        struct.pack_into('<I', data, 0x3cfa, 0xffffffd0)
        state['data'] = data.hex()
        native, _ = self.compare(dict(state=state, input=dict(elapsed=30, stop=True)))
        after = bytes.fromhex(native['state']['data'])
        self.assertEqual(struct.unpack_from('<I', after, 0x3cfa)[0], 2)
        self.assertEqual(struct.unpack_from('<H', after, 0x4eba)[0], registry)
        self.assertEqual(struct.unpack_from('<H', bytes.fromhex(native['state']['records'][str(registry)]), 0)[0], 0)
        print('PASS empty actor registry near-wrap step: native nearby activity stops on the first wrapped 50-unit step.')

    def test_actor_present_near_wrap_activity_matches_native(self):
        state = dict(self.traces[0]['before'])
        state['records'] = dict(state['records'])
        data = bytearray.fromhex(state['data'])
        registry = struct.unpack_from('<H', data, 0x4eba)[0]
        actor = struct.unpack_from('<H', bytes.fromhex(state['records'][str(registry)]), 4)[0]
        entity = bytearray.fromhex(state['records'][str(actor)])
        entity[10] |= 1
        struct.pack_into('<I', entity, 14, 0)
        state['records'][str(actor)] = entity.hex()
        data[0x4eb6] = 1
        data[0x4d1d], data[0x4d1c] = entity[23] + 1, entity[22]
        struct.pack_into('<I', data, 0x3cfa, 0xffffffd0)
        state['data'] = data.hex()
        request = dict(state=state, input=dict(elapsed=30, stop=True))
        native, managed = self.compare(request)
        native_data = bytes.fromhex(native['state']['data'])
        self.assertEqual(struct.unpack_from('<I', native_data, 0x3cfa)[0], 2)
        self.assertEqual(len(native['randomDraws']), 4)
        managed_data = bytes.fromhex(managed['state']['data'])
        self.assertEqual(struct.unpack_from('<I', managed_data, 0x3cfa)[0], 2)
        print('PASS actor-present near-wrap activity: first wrapped 50-unit step matches native gameplay, logical heap and four ordered RNG draws.')

    def test_actor_present_near_wrap_no_due_defaults_fast_forward(self):
        state = dict(self.traces[0]['before'])
        state['records'] = dict(state['records'])
        data = bytearray.fromhex(state['data'])
        registry = struct.unpack_from('<H', data, 0x4eba)[0]
        roster = bytearray.fromhex(state['records'][str(registry)])
        count = struct.unpack_from('<H', roster, 0)[0]
        self.assertGreater(count, 0)
        actor_ids = [struct.unpack_from('<H', roster, 4 + i * 2)[0] for i in range(count)]
        for actor_id in actor_ids:
            entity = bytearray.fromhex(state['records'][str(actor_id)])
            entity[10] |= 1
            struct.pack_into('<I', entity, 14, 0xffffffff)
            state['records'][str(actor_id)] = entity.hex()
        data[0x4eb6] = 1
        struct.pack_into('<I', data, 0x3cfa, 0xffffffd0)
        height = struct.unpack_from('<H', data, 0x480)[0]
        width = struct.unpack_from('<H', data, 0x482)[0]
        radius = struct.unpack_from('<H', data, 0x4d20)[0]
        object_words = [0] * 256
        for index in range(1, 256):
            handle = struct.unpack_from('<H', data, 0x4960 + index * 2)[0]
            if handle:
                object_words[index] = struct.unpack_from('<H', bytes.fromhex(state['records'][str(handle)]), 0)[0]
        indices = [data[0xce4 + i * 3] for i in range(height * 64)]
        safe = next(((x, y) for y in range(height) for x in range(width)
                     if not any(indices[yy * 64 + xx] and object_words[indices[yy * 64 + xx]]
                                for yy in range(max(0, y - radius), min(height, y + radius + 1))
                                for xx in range(max(0, x - radius), min(width, x + radius + 1)))), None)
        self.assertIsNotNone(safe)
        data[0x4d1d], data[0x4d1c] = safe
        state['data'] = data.hex()
        request = dict(state=state, input=dict(elapsed=30, stop=True))
        managed = self.managed_step(request)
        self.assertIsNone(managed['unsupported'])
        self.assertEqual(managed['result'], 1)
        self.assertEqual(managed['randomDraws'], [])
        self.assertEqual(struct.unpack_from('<I', bytes.fromhex(managed['state']['data']), 0x3cfa)[0], 0xfee)
        for actor_id in actor_ids:
            entity_after = bytes.fromhex(managed['state']['records'][str(actor_id)])
            self.assertEqual(struct.unpack_from('<I', entity_after, 14)[0], 0xfff)
        self.assertEqual(managed['state']['nextHandle'], state['nextHandle'])
        print('PASS actor-present near-wrap with awake default handlers due after target: managed no-op fast-forward and clock rebase.')

    def test_reserved_actor_present_near_wrap_due_actor(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-near-wrap-due-actor-reservation-v2.json').read_text())
        state = dict(self.traces[reservation['baseTraceIndex']]['before'])
        canonical = json.dumps(state, sort_keys=True, separators=(',', ':')).encode()
        self.assertEqual(hashlib.sha256(canonical).hexdigest(), reservation['baseStateSha256'])
        state['records'] = dict(state['records'])
        data = bytearray.fromhex(state['data'])
        registry = struct.unpack_from('<H', data, 0x4eba)[0]
        roster = bytearray.fromhex(state['records'][str(registry)])
        actor_id = struct.unpack_from('<H', roster, 4)[0]
        struct.pack_into('<H', roster, 0, reservation['transform']['actorRosterCount'])
        state['records'][str(registry)] = roster.hex()
        actor = bytearray.fromhex(state['records'][str(actor_id)])
        actor[10] |= 1
        actor[23], actor[22] = reservation['transform']['actorPosition']
        struct.pack_into('<I', actor, 14, reservation['transform']['actorNextAction'])
        state['records'][str(actor_id)] = actor.hex()
        struct.pack_into('<I', data, 0x3cfa, int(reservation['transform']['worldClock'], 16))
        data[0x4d1d], data[0x4d1c] = reservation['transform']['playerPosition']
        data[0x4eb6] = 1
        state['data'] = data.hex()
        request = dict(state=state, input=dict(elapsed=reservation['transform']['elapsed'],
                                               stop=reservation['transform']['stopOnActivity']))
        native, managed = self.compare(request)
        for result in (native, managed):
            after = bytes.fromhex(result['state']['data'])
            self.assertEqual(struct.unpack_from('<I', after, 0x3cfa)[0], 102)
            self.assertEqual(struct.unpack_from('<H', after, 0x4eba)[0], registry)
        self.assertNotEqual(native['result'], 1)
        self.assertTrue(native['randomDraws'])
        print('PASS reserved due-actor near-wrap scheduler state: native and managed activity, clock and RNG match.')

    def test_unreachable_near_wrap_target_refuses_atomically(self):
        state = dict(self.traces[0]['before'])
        state['records'] = dict(state['records'])
        data = bytearray.fromhex(state['data'])
        registry = struct.unpack_from('<H', data, 0x4eba)[0]
        roster = bytes.fromhex(state['records'][str(registry)])
        count = struct.unpack_from('<H', roster)[0]
        for index in range(count):
            actor_id = struct.unpack_from('<H', roster, 4 + index * 2)[0]
            actor = bytearray.fromhex(state['records'][str(actor_id)])
            actor[10] |= 1
            struct.pack_into('<I', actor, 14, 0xffffffff)
            state['records'][str(actor_id)] = actor.hex()
        struct.pack_into('<I', data, 0x3cfa, 0xffffffd0)
        data[0x4d1d], data[0x4d1c] = 2, 2
        data[0x4eb6] = 1
        state['data'] = data.hex()
        result = self.managed_step(dict(state=state, input=dict(elapsed=47, stop=True)))
        self.assertEqual(result['evidenceReads'], [])
        self.assertIn('no reachable 50-unit clock tick', result['unsupported'])
        self.assertEqual(result['state'], state, 'Nonterminating native clock input must refuse without publishing partial scheduler state.')
        print('PASS unreachable near-wrap target refuses atomically after proving no actor deadline can terminate the native loop.')

    def test_actor_present_near_wrap_inactive_custom_fallthrough_matches_native(self):
        fixtures = {'Giant Bat': 'entity-giant-bat-episode-1.json.gz',
                    'Hrungnir': 'entity-hrungnir-episode-1.json.gz'}
        for name, filename in fixtures.items():
            with self.subTest(handler=name):
                traces = json.loads(gzip.decompress((ROOT / 'evidence/ghidra' / filename).read_bytes()))['traces']
                trace = next(t for t in traces if t.get('activity', 0) == 0)
                state = dict(trace['before'])
                state['records'] = dict(state['records'])
                data = bytearray.fromhex(state['data'])
                registry = struct.unpack_from('<H', data, 0x4eba)[0]
                actor_id = trace['actor']
                roster = bytearray.fromhex(state['records'][str(registry)])
                struct.pack_into('<HH', roster, 0, 1, struct.unpack_from('<H', roster, 2)[0])
                struct.pack_into('<H', roster, 4, actor_id)
                state['records'][str(registry)] = roster.hex()
                actor = bytearray.fromhex(state['records'][str(actor_id)])
                actor[10] |= 1
                struct.pack_into('<I', actor, 14, 0xffffffff)
                state['records'][str(actor_id)] = actor.hex()
                struct.pack_into('<I', data, 0x3cfa, 0xffffffd0)
                data[0x4eb6] = 1
                height, width = struct.unpack_from('<HH', data, 0x480)
                radius = struct.unpack_from('<H', data, 0x4d20)[0]
                object_words = [0] * 256
                for index in range(1, 256):
                    handle = struct.unpack_from('<H', data, 0x4960 + index * 2)[0]
                    if handle:
                        object_words[index] = struct.unpack_from('<H', bytes.fromhex(state['records'][str(handle)]), 0)[0]
                indices = [data[0xce4 + i * 3] for i in range(height * 64)]
                safe = next(((x, y) for y in range(height) for x in range(width)
                             if not any(indices[yy * 64 + xx] and object_words[indices[yy * 64 + xx]]
                                        for yy in range(max(0, y - radius), min(height, y + radius + 1))
                                        for xx in range(max(0, x - radius), min(width, x + radius + 1)))), None)
                self.assertIsNotNone(safe)
                data[0x4d1d], data[0x4d1c] = safe
                state['data'] = data.hex()
                native, _ = self.compare(dict(state=state, input=dict(elapsed=50, stop=True)))
                self.assertEqual(struct.unpack_from('<I', bytes.fromhex(native['state']['data']), 0x3cfa)[0], 2)
                self.assertEqual(native['randomDraws'], [])
        print('PASS inactive Giant Bat and Hrungnir near-wrap callbacks: native and managed fallthrough match at target.')

    def test_actor_present_near_wrap_glob_due_callback_matches_native(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-near-wrap-glob-reservation-v2.json').read_text())
        traces = json.loads(gzip.decompress((ROOT / reservation['baseEvidence']).read_bytes()))['traces']
        trace = traces[reservation['baseTraceIndex']]
        state = dict(trace['before']); canonical = json.dumps(state, sort_keys=True, separators=(',', ':')).encode()
        self.assertEqual(hashlib.sha256(canonical).hexdigest(), reservation['baseStateSha256'])
        state['records'] = dict(state['records']); data = bytearray.fromhex(state['data'])
        registry = struct.unpack_from('<H', data, 0x4eba)[0]; actor_id = trace['actor']
        roster = bytearray.fromhex(state['records'][str(registry)])
        struct.pack_into('<HH', roster, 0, 1, struct.unpack_from('<H', roster, 2)[0])
        struct.pack_into('<H', roster, 4, actor_id); state['records'][str(registry)] = roster.hex()
        actor = bytearray.fromhex(state['records'][str(actor_id)]); actor[10] |= 1
        self.assertEqual(actor[1], 36, 'Reserved callback case must be the Glob dispatch.')
        struct.pack_into('<I', actor, 14, int(reservation['transform']['actorNextAction'], 16))
        state['records'][str(actor_id)] = actor.hex()
        struct.pack_into('<I', data, 0x3cfa, int(reservation['transform']['worldClock'], 16))
        data[0x4d1d], data[0x4d1c] = reservation['transform']['playerPosition']; data[0x4eb6] = 1
        state['data'] = data.hex()
        native, managed = self.compare(dict(state=state, input=dict(
            elapsed=reservation['transform']['elapsed'], stop=reservation['transform']['stopOnActivity'])))
        for result in (native, managed):
            after = bytes.fromhex(result['state']['data'])
            self.assertEqual(struct.unpack_from('<I', after, 0x3cfa)[0], 0x102)
            self.assertEqual(struct.unpack_from('<I', bytes.fromhex(result['state']['records'][str(actor_id)]), 14)[0], 0x102)
        self.assertEqual(native['result'], 1)
        self.assertEqual(native['randomDraws'], [])
        print('PASS reserved Glob callback across clock rollover: inactive ticks2/52, due activity at102.')

    def test_actor_present_pre_target_wrap_glob_dispatch_matches_native(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-near-wrap-glob-event-step-reservation.json').read_text())
        traces = json.loads(gzip.decompress((ROOT / reservation['baseEvidence']).read_bytes()))['traces']
        trace = traces[reservation['baseTraceIndex']]
        state = dict(trace['before']); canonical = json.dumps(state, sort_keys=True, separators=(',', ':')).encode()
        self.assertEqual(hashlib.sha256(canonical).hexdigest(), reservation['baseStateSha256'])
        state['records'] = dict(state['records']); data = bytearray.fromhex(state['data'])
        registry = struct.unpack_from('<H', data, 0x4eba)[0]; actor_id = trace['actor']
        roster = bytearray.fromhex(state['records'][str(registry)])
        struct.pack_into('<HH', roster, 0, 1, struct.unpack_from('<H', roster, 2)[0])
        struct.pack_into('<H', roster, 4, actor_id); state['records'][str(registry)] = roster.hex()
        actor = bytearray.fromhex(state['records'][str(actor_id)]); actor[10] |= 1
        self.assertEqual(actor[1], 36, 'Reserved callback case must be the Glob dispatch.')
        struct.pack_into('<I', actor, 14, int(reservation['transform']['actorNextAction'], 16))
        state['records'][str(actor_id)] = actor.hex()
        struct.pack_into('<I', data, 0x3cfa, int(reservation['transform']['worldClock'], 16))
        data[0x4d1d], data[0x4d1c] = reservation['transform']['playerPosition']
        struct.pack_into('<H', data, 0x4d20, reservation['transform']['nearbyRadius'])
        data[0x4eb6] = 1; state['data'] = data.hex()
        native, _ = self.compare(dict(state=state, input=dict(
            elapsed=reservation['transform']['elapsed'], stop=reservation['transform']['stopOnActivity'])))
        self.assertEqual(native['result'], 0)
        self.assertEqual(len(native['randomDraws']), 30)
        self.assertEqual(struct.unpack_from('<I', bytes.fromhex(native['state']['data']), 0x3cfa)[0], 0x28c)
        print('PASS reserved Glob near-wrap due sequence: full gameplay state and ordered RNG match through target.')

    def test_sleeping_glob_rng_wake_callbacks_match_native(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-near-wrap-sleeping-glob-wake-roll-reservation.json').read_text())
        trace = json.loads(gzip.decompress((ROOT / reservation['baseEvidence']).read_bytes()))['traces'][reservation['baseTraceIndex']]
        state = dict(trace['before']); canonical = json.dumps(state, sort_keys=True, separators=(',', ':')).encode()
        self.assertEqual(hashlib.sha256(canonical).hexdigest(), reservation['baseStateSha256'])
        state['records'] = dict(state['records']); data = bytearray.fromhex(state['data'])
        registry = struct.unpack_from('<H', data, 0x4eba)[0]; actor_id = trace['actor']
        roster = bytearray.fromhex(state['records'][str(registry)])
        struct.pack_into('<HH', roster, 0, 1, struct.unpack_from('<H', roster, 2)[0])
        struct.pack_into('<H', roster, 4, actor_id); state['records'][str(registry)] = roster.hex()
        actor = bytearray.fromhex(state['records'][str(actor_id)]); actor[10] &= 0xfe
        self.assertEqual(actor[1], 36, 'Reserved callback case must be the Glob dispatch.')
        struct.pack_into('<I', actor, 14, int(reservation['transform']['actorNextAction'], 16))
        state['records'][str(actor_id)] = actor.hex()
        struct.pack_into('<I', data, 0x3cfa, int(reservation['transform']['worldClock'], 16))
        struct.pack_into('<I', data, 0x4eb2, int(reservation['transform']['randomSeed'], 16))
        data[0x4d1d], data[0x4d1c] = reservation['transform']['playerPosition']
        struct.pack_into('<H', data, 0x4d20, reservation['transform']['nearbyRadius'])
        data[0x4eb6] = 1; state['data'] = data.hex()
        native, _ = self.compare(dict(state=state, input=dict(
            elapsed=reservation['transform']['elapsed'], stop=reservation['transform']['stopOnActivity'])))
        after = bytes.fromhex(native['state']['records'][str(actor_id)])
        final_data = bytes.fromhex(native['state']['data'])
        self.assertEqual([(draw['bound'], draw['value']) for draw in native['randomDraws'][:3]], [(2, 0), (2, 1), (3, 2)])
        self.assertEqual(len(native['randomDraws']), 6)
        self.assertTrue(after[10] & 1)
        self.assertEqual(struct.unpack_from('<I', after, 14)[0], 0x49)
        self.assertEqual(struct.unpack_from('<I', final_data, 0x3cfa)[0], 0x34)
        self.assertEqual(native['messages'], ['The Gelatinous Glob hits you!'])
        print('PASS reserved sleeping Glob fails one wake roll, wakes on the next callback, and acts with native RNG order.')

    def test_actor_present_pre_target_wrap_thief_theft_matches_native(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-near-wrap-thief-reservation.json').read_text())
        traces = json.loads(gzip.decompress((ROOT / reservation['baseEvidence']).read_bytes()))['traces']
        trace = traces[reservation['baseTraceIndex']]
        state = dict(trace['before']); canonical = json.dumps(state, sort_keys=True, separators=(',', ':')).encode()
        self.assertEqual(hashlib.sha256(canonical).hexdigest(), reservation['baseStateSha256'])
        state['records'] = dict(state['records']); data = bytearray.fromhex(state['data'])
        registry = struct.unpack_from('<H', data, 0x4eba)[0]; actor_id = trace['actor']
        roster = bytearray.fromhex(state['records'][str(registry)])
        struct.pack_into('<HH', roster, 0, 1, struct.unpack_from('<H', roster, 2)[0])
        struct.pack_into('<H', roster, 4, actor_id); state['records'][str(registry)] = roster.hex()
        actor = bytearray.fromhex(state['records'][str(actor_id)]); actor[10] |= 1
        self.assertEqual(actor[1], 0, 'Reserved callback case must be the Thief dispatch.')
        struct.pack_into('<I', actor, 14, int(reservation['transform']['actorNextAction'], 16))
        state['records'][str(actor_id)] = actor.hex()
        struct.pack_into('<I', data, 0x3cfa, int(reservation['transform']['worldClock'], 16))
        data[0x4d1d], data[0x4d1c] = reservation['transform']['playerPosition']
        struct.pack_into('<H', data, 0x4d20, reservation['transform']['nearbyRadius'])
        data[0x4eb6] = 1; state['data'] = data.hex()
        native, _ = self.compare(dict(state=state, input=dict(
            elapsed=reservation['transform']['elapsed'], stop=reservation['transform']['stopOnActivity'])))
        self.assertEqual(native['messages'], ['You feel a tug on your purse'])
        self.assertEqual(len(native['randomDraws']), 3)
        self.assertEqual(struct.unpack_from('<I', bytes.fromhex(native['state']['data']), 0x3cfa)[0], 0x34)
        print('PASS reserved awake Thief near-wrap callback and item theft: full state and ordered RNG match.')

    def test_sleeping_thief_rng_wake_callbacks_match_native(self):
        for reservation_name in ('episode-1-near-wrap-sleeping-thief-wake-roll-reservation.json',
                                 'episode-1-near-wrap-sleeping-thief-failed-wake-roll-reservation.json'):
            with self.subTest(reservation=reservation_name):
                reservation = json.loads((ROOT / 'analysis/recovery' / reservation_name).read_text())
                native, actor_id = self.compare_sleeping_custom_handler(reservation, 0)
                after = bytes.fromhex(native['state']['records'][str(actor_id)])
                final_data = bytes.fromhex(native['state']['data'])
                expected_wake = [(2, value) for value in reservation['transform']['expectedWakeRolls']]
                expected_draws = [tuple(draw) for draw in reservation['validation']['draws']]
                self.assertEqual([(draw['bound'], draw['value']) for draw in native['randomDraws'][:len(expected_wake)]], expected_wake)
                self.assertEqual([(draw['bound'], draw['value']) for draw in native['randomDraws']], expected_draws)
                self.assertEqual(native['messages'], reservation['validation']['messages'])
                self.assertTrue(after[10] & 1)
                self.assertEqual(struct.unpack_from('<I', after, 14)[0], 0x34)
                self.assertEqual(struct.unpack_from('<I', final_data, 0x3cfa)[0], 0x34)
        print('PASS reserved sleeping Thief wake callbacks, including failed-then-success, match native.')

    def compare_sleeping_custom_handler(self, reservation, expected_species):
        trace = json.loads(gzip.decompress((ROOT / reservation['baseEvidence']).read_bytes()))['traces'][reservation['baseTraceIndex']]
        state = dict(trace['before']); canonical = json.dumps(state, sort_keys=True, separators=(',', ':')).encode()
        self.assertEqual(hashlib.sha256(canonical).hexdigest(), reservation['baseStateSha256'])
        state['records'] = dict(state['records']); data = bytearray.fromhex(state['data'])
        registry = struct.unpack_from('<H', data, 0x4eba)[0]; actor_id = trace['actor']
        roster = bytearray.fromhex(state['records'][str(registry)])
        struct.pack_into('<HH', roster, 0, 1, struct.unpack_from('<H', roster, 2)[0])
        struct.pack_into('<H', roster, 4, actor_id); state['records'][str(registry)] = roster.hex()
        actor = bytearray.fromhex(state['records'][str(actor_id)]); actor[10] &= 0xfe
        self.assertEqual(actor[1], expected_species, 'Reserved callback case must match its custom dispatch.')
        if 'actorHealth' in reservation['transform']:
            struct.pack_into('<HH', actor, 2, reservation['transform']['actorHealth'],
                             reservation['transform']['actorMaximumHealth'])
            struct.pack_into('<H', actor, 30, reservation['transform']['actorTimer'])
        struct.pack_into('<I', actor, 14, int(reservation['transform']['actorNextAction'], 16))
        state['records'][str(actor_id)] = actor.hex()
        struct.pack_into('<I', data, 0x3cfa, int(reservation['transform']['worldClock'], 16))
        struct.pack_into('<I', data, 0x4eb2, int(reservation['transform']['randomSeed'], 16))
        data[0x4d1d], data[0x4d1c] = reservation['transform']['playerPosition']
        struct.pack_into('<H', data, 0x4d20, reservation['transform']['nearbyRadius'])
        data[0x4eb6] = 1; state['data'] = data.hex()
        native, _ = self.compare(dict(state=state, input=dict(
            elapsed=reservation['transform']['elapsed'], stop=reservation['transform']['stopOnActivity'])))
        return native, actor_id

    def test_sleeping_giant_bat_wake_callbacks_match_native(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-near-wrap-sleeping-bat-wake-roll-reservation.json').read_text())
        native, actor_id = self.compare_sleeping_custom_handler(reservation, 54)
        after = bytes.fromhex(native['state']['records'][str(actor_id)])
        final_data = bytes.fromhex(native['state']['data'])
        self.assertEqual([(draw['bound'], draw['value']) for draw in native['randomDraws']],
                         [(2, 0), (2, 1), (100, 24), (2, 0), (100, 0), (2, 1)])
        self.assertEqual(native['messages'], ['The Giant Bat bites you!', 'You are vulnerable to the attack!',
                                              'The Giant Bat bites you!', 'You are vulnerable to the attack!'])
        self.assertEqual(struct.unpack_from('<H', after, 10)[0], 0x000f)
        self.assertEqual(struct.unpack_from('<I', after, 14)[0], 0x44)
        self.assertEqual(struct.unpack_from('<I', final_data, 0x3cfa)[0], 0x34)
        print('PASS reserved sleeping Giant Bat wakes, takes its due bite, then follows its flit gate with native RNG order.')

    def test_sleeping_giant_bat_blocked_sight_callbacks_match_native(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-near-wrap-sleeping-bat-blocked-sight-reservation.json').read_text())
        native, actor_id = self.compare_sleeping_custom_handler(reservation, 54)
        after = bytes.fromhex(native['state']['records'][str(actor_id)])
        final_data = bytes.fromhex(native['state']['data'])
        self.assertEqual(native['randomDraws'], [])
        self.assertEqual(struct.unpack_from('<H', after, 10)[0], 0x000e)
        self.assertEqual(struct.unpack_from('<I', after, 14)[0], 0x0fee)
        self.assertEqual(struct.unpack_from('<I', final_data, 0x3cfa)[0], 0x0fee)
        self.assertEqual(native['messages'], [])
        print('PASS reserved sleeping Giant Bat blocked-sight callback matches native clock rebase without wake RNG.')

    def test_sleeping_troll_healing_and_wake_callbacks_match_native(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-near-wrap-sleeping-troll-healing-wake-reservation.json').read_text())
        native, actor_id = self.compare_sleeping_custom_handler(reservation, 17)
        after = bytes.fromhex(native['state']['records'][str(actor_id)])
        final_data = bytes.fromhex(native['state']['data'])
        expected_wake = [(2, value) for value in reservation['transform']['expectedWakeRolls']]
        self.assertEqual([(draw['bound'], draw['value']) for draw in native['randomDraws'][:2]], expected_wake)
        self.assertEqual([(draw['bound'], draw['value']) for draw in native['randomDraws']],
                         [(2, 0), (2, 1), (100, 4), (6, 5), (6, 3)])
        self.assertEqual(native['messages'], ['The Gruesome Troll hits you!', 'You are vulnerable to the attack!'])
        self.assertEqual(struct.unpack_from('<h', after, 2)[0], 21)
        self.assertEqual(struct.unpack_from('<H', after, 30)[0], 42)
        self.assertTrue(after[10] & 1)
        self.assertEqual(struct.unpack_from('<I', after, 14)[0], 0x39)
        self.assertEqual(struct.unpack_from('<I', final_data, 0x3cfa)[0], 0x34)
        print('PASS reserved sleeping Troll healing deadlines and failed/successful wake callbacks match native.')

    def test_sleeping_hrungnir_default_callbacks_match_native(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-near-wrap-sleeping-hrungnir-reservation.json').read_text())
        native, actor_id = self.compare_sleeping_custom_handler(reservation, 74)
        after = bytes.fromhex(native['state']['records'][str(actor_id)])
        final_data = bytes.fromhex(native['state']['data'])
        self.assertEqual([(draw['bound'], draw['value']) for draw in native['randomDraws']],
                         [(2, 0), (2, 1), (100, 88), (8, 4), (8, 5), (8, 6)])
        self.assertEqual(native['messages'], ['Hrungnir throws a boulder at you and hits!', 'You are vulnerable to the attack!'])
        self.assertEqual(struct.unpack_from('<H', after, 10)[0], 0x000f)
        self.assertEqual(struct.unpack_from('<I', after, 14)[0], 0x34)
        self.assertEqual(struct.unpack_from('<I', final_data, 0x3cfa)[0], 0x34)
        print('PASS reserved sleeping Hrungnir uses the default wake and due-turn path with native RNG order.')

    def test_sleeping_hrungnir_blocked_sight_fast_forward_matches_native(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-near-wrap-sleeping-hrungnir-blocked-sight-reservation.json').read_text())
        native, actor_id = self.compare_sleeping_custom_handler(reservation, 74)
        after = bytes.fromhex(native['state']['records'][str(actor_id)])
        final_data = bytes.fromhex(native['state']['data'])
        self.assertEqual(native['randomDraws'], [])
        self.assertEqual(native['messages'], [])
        self.assertEqual(struct.unpack_from('<H', after, 10)[0], 0x000e)
        self.assertEqual(struct.unpack_from('<I', after, 14)[0], 0x00000fee)
        self.assertEqual(struct.unpack_from('<I', final_data, 0x3cfa)[0], 0x00000fee)
        print('PASS reserved blocked-sight Hrungnir sleeper synchronizes at the native rebase without wake RNG.')

    def test_actor_present_pre_target_wrap_manticore_tailspikes_match_native(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-near-wrap-manticore-reservation.json').read_text())
        traces = json.loads(gzip.decompress((ROOT / reservation['baseEvidence']).read_bytes()))['traces']
        trace = traces[reservation['baseTraceIndex']]
        state = dict(trace['before']); canonical = json.dumps(state, sort_keys=True, separators=(',', ':')).encode()
        self.assertEqual(hashlib.sha256(canonical).hexdigest(), reservation['baseStateSha256'])
        state['records'] = dict(state['records']); data = bytearray.fromhex(state['data'])
        registry = struct.unpack_from('<H', data, 0x4eba)[0]; actor_id = trace['actor']
        roster = bytearray.fromhex(state['records'][str(registry)])
        struct.pack_into('<HH', roster, 0, 1, struct.unpack_from('<H', roster, 2)[0])
        struct.pack_into('<H', roster, 4, actor_id); state['records'][str(registry)] = roster.hex()
        actor = bytearray.fromhex(state['records'][str(actor_id)]); actor[10] |= 1
        self.assertEqual(actor[1], 55, 'Reserved callback case must be the Manticore dispatch.')
        struct.pack_into('<I', actor, 14, int(reservation['transform']['actorNextAction'], 16))
        state['records'][str(actor_id)] = actor.hex()
        struct.pack_into('<I', data, 0x3cfa, int(reservation['transform']['worldClock'], 16))
        data[0x4d1d], data[0x4d1c] = reservation['transform']['playerPosition']
        struct.pack_into('<H', data, 0x4d20, reservation['transform']['nearbyRadius'])
        data[0x4eb6] = 1; state['data'] = data.hex()
        native, _ = self.compare(dict(state=state, input=dict(
            elapsed=reservation['transform']['elapsed'], stop=reservation['transform']['stopOnActivity'])),
            allowed_data_differences=(0x4142,))
        self.assertEqual(len(native['randomDraws']), 12)
        self.assertEqual(struct.unpack_from('<I', bytes.fromhex(native['state']['data']), 0x3cfa)[0], 0x34)
        self.assertEqual(struct.unpack_from('<H', bytes.fromhex(native['state']['records'][str(actor_id)]), 30)[0], 3)
        self.assertIn('tailspikes hit you', ' '.join(native['messages']))
        print('PASS reserved Manticore near-wrap callback and tailspikes: full state and ordered RNG match.')

    def test_actor_present_pre_target_wrap_troll_periodic_healing_matches_native(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-near-wrap-troll-healing-reservation-v2.json').read_text())
        traces = json.loads(gzip.decompress((ROOT / reservation['baseEvidence']).read_bytes()))['traces']
        trace = traces[reservation['baseTraceIndex']]
        state = dict(trace['before']); canonical = json.dumps(state, sort_keys=True, separators=(',', ':')).encode()
        self.assertEqual(hashlib.sha256(canonical).hexdigest(), reservation['baseStateSha256'])
        state['records'] = dict(state['records']); data = bytearray.fromhex(state['data'])
        registry = struct.unpack_from('<H', data, 0x4eba)[0]; actor_id = trace['actor']
        roster = bytearray.fromhex(state['records'][str(registry)])
        struct.pack_into('<HH', roster, 0, 1, struct.unpack_from('<H', roster, 2)[0])
        struct.pack_into('<H', roster, 4, actor_id); state['records'][str(registry)] = roster.hex()
        actor = bytearray.fromhex(state['records'][str(actor_id)]); actor[10] |= 1
        self.assertEqual(actor[1], 17, 'Reserved callback case must be the Gruesome Troll dispatch.')
        struct.pack_into('<HH', actor, 2, reservation['transform']['actorHealth'],
                         reservation['transform']['actorMaximumHealth'])
        struct.pack_into('<H', actor, 30, reservation['transform']['actorTimer'])
        struct.pack_into('<I', actor, 14, int(reservation['transform']['actorNextAction'], 16))
        state['records'][str(actor_id)] = actor.hex()
        struct.pack_into('<I', data, 0x3cfa, int(reservation['transform']['worldClock'], 16))
        data[0x4d1d], data[0x4d1c] = reservation['transform']['playerPosition']
        struct.pack_into('<H', data, 0x4d20, reservation['transform']['nearbyRadius'])
        data[0x4eb6] = 1; state['data'] = data.hex()
        native, _ = self.compare(dict(state=state, input=dict(
            elapsed=reservation['transform']['elapsed'], stop=reservation['transform']['stopOnActivity'])))
        after = bytes.fromhex(native['state']['records'][str(actor_id)])
        self.assertEqual(len(native['randomDraws']), 3)
        self.assertEqual(struct.unpack_from('<h', after, 2)[0], 22)
        self.assertEqual(struct.unpack_from('<H', after, 30)[0], 62)
        self.assertEqual(struct.unpack_from('<I', bytes.fromhex(native['state']['data']), 0x3cfa)[0], 0x66)
        print('PASS reserved Troll near-wrap periodic healing and due attack: full state and RNG match.')

    def test_sleeping_default_actor_wakes_on_first_pre_target_wrap_step(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-near-wrap-sleeping-wake-reservation.json').read_text())
        traces = json.loads(gzip.decompress((ROOT / reservation['baseEvidence']).read_bytes()))['traces']
        trace = traces[reservation['baseTraceIndex']]
        state = dict(trace['before']); canonical = json.dumps(state, sort_keys=True, separators=(',', ':')).encode()
        self.assertEqual(hashlib.sha256(canonical).hexdigest(), reservation['baseStateSha256'])
        state['records'] = dict(state['records']); data = bytearray.fromhex(state['data'])
        registry = struct.unpack_from('<H', data, 0x4eba)[0]; roster = bytearray.fromhex(state['records'][str(registry)])
        count = struct.unpack_from('<H', roster)[0]
        actor_ids = [struct.unpack_from('<H', roster, 4 + index * 2)[0] for index in range(count)]
        for index, actor_id in enumerate(actor_ids):
            actor = bytearray.fromhex(state['records'][str(actor_id)])
            if index == 0:
                actor[10] &= 0xfe
                struct.pack_into('<I', actor, 14, int(reservation['transform']['firstActorNextAction'], 16))
            else:
                actor[10] |= 1
                struct.pack_into('<I', actor, 14, int(reservation['transform']['otherActorsNextAction'], 16))
            state['records'][str(actor_id)] = actor.hex()
        struct.pack_into('<I', data, 0x3cfa, int(reservation['transform']['worldClock'], 16))
        data[0x4d1d], data[0x4d1c] = reservation['transform']['playerPosition']
        struct.pack_into('<H', data, 0x4d20, reservation['transform']['nearbyRadius'])
        data[0x4eb6] = 1; state['data'] = data.hex()
        native, _ = self.compare(dict(state=state, input=dict(
            elapsed=reservation['transform']['elapsed'], stop=reservation['transform']['stopOnActivity'])))
        first = bytes.fromhex(native['state']['records'][str(actor_ids[0])])
        self.assertEqual(len(native['randomDraws']), 5)
        self.assertTrue(first[10] & 1)
        self.assertEqual(struct.unpack_from('<I', first, 14)[0], 0x96)
        self.assertEqual(struct.unpack_from('<I', bytes.fromhex(native['state']['data']), 0x3cfa)[0], 0x66)
        print('PASS reserved sleeping default actor wakes at wrapped tick and continues through due action.')

    def test_sleeping_default_actor_without_wake_random(self):
        for reservation_name in ('episode-1-near-wrap-sleeping-no-wake-reservation.json',
                                 'episode-1-near-wrap-sleeping-out-of-range-reservation.json',
                                 'episode-1-near-wrap-sleeping-blocked-sight-reservation.json'):
            with self.subTest(reservation=reservation_name):
                self.compare_sleeping_default_actor(reservation_name)

    def compare_sleeping_default_actor(self, reservation_name):
        reservation = json.loads((ROOT / 'analysis/recovery' / reservation_name).read_text())
        traces = json.loads(gzip.decompress((ROOT / reservation['baseEvidence']).read_bytes()))['traces']
        trace = traces[reservation['baseTraceIndex']]
        state = dict(trace['before']); state['records'] = dict(state['records'])
        data = bytearray.fromhex(state['data'])
        registry = struct.unpack_from('<H', data, 0x4eba)[0]
        roster = bytes.fromhex(state['records'][str(registry)])
        actor_ids = [struct.unpack_from('<H', roster, 4 + index * 2)[0]
                     for index in range(struct.unpack_from('<H', roster)[0])]
        for index, actor_id in enumerate(actor_ids):
            actor = bytearray.fromhex(state['records'][str(actor_id)])
            if index == 0:
                actor[10] &= 0xfe
                flags = struct.unpack_from('<H', actor, 10)[0] | int(reservation['transform']['firstActorNoWakeFlag'], 16)
                struct.pack_into('<H', actor, 10, flags)
                struct.pack_into('<I', actor, 14, 0x64)
            elif index == reservation['transform']['dueActorIndex']:
                actor[10] |= 1
                actor[23], actor[22] = reservation['transform']['dueActorPosition']
                struct.pack_into('<I', actor, 14, int(reservation['transform']['dueActorNextAction'], 16))
            else:
                actor[10] |= 1
                struct.pack_into('<I', actor, 14, int(reservation['transform']['otherActorsNextAction'], 16))
            state['records'][str(actor_id)] = actor.hex()
        struct.pack_into('<I', data, 0x3cfa, int(reservation['transform']['worldClock'], 16))
        data[0x4d1d], data[0x4d1c] = reservation['transform']['playerPosition']
        if reservation['transform'].get('blockedSight'):
            first_actor = bytearray.fromhex(state['records'][str(actor_ids[0])])
            player_x, player_y = reservation['transform']['playerPosition']
            for x in range(first_actor[23] + 1, player_x):
                data[0xce2 + (player_y * 64 + x) * 3] = 0
        struct.pack_into('<H', data, 0x4d20, reservation['transform']['nearbyRadius'])
        player_cell = 0xce3 + (data[0x4d1c] * 64 + data[0x4d1d]) * 3
        if reservation['transform']['playerCellSeen']:
            data[player_cell] |= 4
        data[0x4eb6] = 1; state['data'] = data.hex()
        native, _ = self.compare(dict(state=state, input=dict(
            elapsed=reservation['transform']['elapsed'], stop=reservation['transform']['stopOnActivity'])))
        sleeping = bytes.fromhex(native['state']['records'][str(actor_ids[0])])
        final_data = bytes.fromhex(native['state']['data'])
        if reservation['transform'].get('blockedSight'):
            self.assertEqual([(draw['bound'], draw['value']) for draw in native['randomDraws']], [(100, 61), (3, 0)])
        self.assertEqual(len(native['randomDraws']), 2)
        self.assertEqual(native['messages'], ['The Goblin hits you!'])
        expected_flags = 0x000e | int(reservation['transform']['firstActorNoWakeFlag'], 16)
        self.assertEqual(struct.unpack_from('<H', sleeping, 10)[0], expected_flags)
        self.assertEqual(struct.unpack_from('<I', sleeping, 14)[0], 0x66)
        goblin = bytes.fromhex(native['state']['records'][str(actor_ids[reservation['transform']['dueActorIndex']])])
        self.assertEqual(struct.unpack_from('<I', goblin, 14)[0], 0x96)
        self.assertEqual(struct.unpack_from('<I', final_data, 0x3cfa)[0], 0x66)
        print('PASS reserved sleeping default actor without a wake draw across event steps before due Goblin attack.')

    def test_sleeping_default_actor_flag80_bypasses_wake_rng(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-near-wrap-sleeping-default-flag80-activity-reservation.json').read_text())
        trace = json.loads(gzip.decompress((ROOT / reservation['baseEvidence']).read_bytes()))['traces'][reservation['baseTraceIndex']]
        state = dict(trace['before']); state['records'] = dict(state['records'])
        data = bytearray.fromhex(state['data']); registry = struct.unpack_from('<H', data, 0x4eba)[0]
        roster = bytes.fromhex(state['records'][str(registry)])
        actor_ids = [struct.unpack_from('<H', roster, 4 + index * 2)[0]
                     for index in range(struct.unpack_from('<H', roster)[0])]
        for index, actor_id in enumerate(actor_ids):
            actor = bytearray.fromhex(state['records'][str(actor_id)])
            if index == 0:
                actor[10] = (actor[10] & 0xfe) | 0x80
                struct.pack_into('<I', actor, 14, 0x64)
            elif index == reservation['transform']['dueActorIndex']:
                actor[10] |= 1; actor[23], actor[22] = reservation['transform']['dueActorPosition']
                struct.pack_into('<I', actor, 14, 0x64)
            else:
                actor[10] |= 1; struct.pack_into('<I', actor, 14, 0xffffffff)
            state['records'][str(actor_id)] = actor.hex()
        struct.pack_into('<I', data, 0x3cfa, int(reservation['transform']['worldClock'], 16))
        struct.pack_into('<I', data, 0x4eb2, int(reservation['transform']['randomSeed'], 16))
        data[0x4d1d], data[0x4d1c] = reservation['transform']['playerPosition']
        struct.pack_into('<H', data, 0x4d20, reservation['transform']['nearbyRadius'])
        data[0x4eb6] = 1; state['data'] = data.hex()
        native, _ = self.compare(dict(state=state, input=dict(
            elapsed=reservation['transform']['elapsed'], stop=reservation['transform']['stopOnActivity'])))
        self.assertEqual([(draw['bound'], draw['value']) for draw in native['randomDraws']],
                         [(100, 83), (6, 1), (6, 1), (6, 0), (100, 68), (3, 0)])
        self.assertEqual(native['messages'], ['The Evil Warrior hits you!', 'The Goblin hits you!'])
        first = bytes.fromhex(native['state']['records'][str(actor_ids[0])])
        self.assertEqual(struct.unpack_from('<H', first, 10)[0], 0x008f)
        self.assertEqual(struct.unpack_from('<I', first, 14)[0], 0x96)
        self.assertEqual(struct.unpack_from('<I', bytes.fromhex(native['state']['data']), 0x3cfa)[0], 0x66)
        print('PASS reserved default flag80 wakes without a wake roll and reaches its due action with native RNG order.')

    def test_sleeping_default_actor_wake_roll_fail_then_success(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-near-wrap-sleeping-wake-roll-reservation.json').read_text())
        traces = json.loads(gzip.decompress((ROOT / reservation['baseEvidence']).read_bytes()))['traces']
        trace = traces[reservation['baseTraceIndex']]
        state = dict(trace['before']); state['records'] = dict(state['records'])
        data = bytearray.fromhex(state['data'])
        registry = struct.unpack_from('<H', data, 0x4eba)[0]
        roster = bytes.fromhex(state['records'][str(registry)])
        actor_ids = [struct.unpack_from('<H', roster, 4 + index * 2)[0]
                     for index in range(struct.unpack_from('<H', roster)[0])]
        for index, actor_id in enumerate(actor_ids):
            actor = bytearray.fromhex(state['records'][str(actor_id)])
            if index == 0:
                actor[10] &= 0xfe
                struct.pack_into('<I', actor, 14, int(reservation['transform']['firstActorNextAction'], 16))
            else:
                actor[10] |= 1
                struct.pack_into('<I', actor, 14, int(reservation['transform']['otherActorsNextAction'], 16))
            state['records'][str(actor_id)] = actor.hex()
        struct.pack_into('<I', data, 0x3cfa, int(reservation['transform']['worldClock'], 16))
        struct.pack_into('<I', data, 0x4eb2, int(reservation['transform']['randomSeed'], 16))
        data[0x4d1d], data[0x4d1c] = reservation['transform']['playerPosition']
        struct.pack_into('<H', data, 0x4d20, reservation['transform']['nearbyRadius'])
        data[0x4eb6] = 1; state['data'] = data.hex()
        native, _ = self.compare(dict(state=state, input=dict(
            elapsed=reservation['transform']['elapsed'], stop=reservation['transform']['stopOnActivity'])))
        actor = bytes.fromhex(native['state']['records'][str(actor_ids[0])])
        final_data = bytes.fromhex(native['state']['data'])
        self.assertEqual([(draw['bound'], draw['value']) for draw in native['randomDraws'][:2]], [(2, 0), (2, 1)])
        self.assertEqual(len(native['randomDraws']), 6)
        self.assertTrue(struct.unpack_from('<H', actor, 10)[0] & 1)
        self.assertEqual(struct.unpack_from('<I', actor, 14)[0], 0x34)
        self.assertEqual(struct.unpack_from('<I', final_data, 0x3cfa)[0], 0x34)
        self.assertEqual(native['messages'], ['The Evil Warrior hits you!'])
        print('PASS reserved sleeping actor failed first wake roll, woke on next callback, and acted with native RNG order.')

    def test_sleeping_manticore_wake_suppression_before_due_roster_actor(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-near-wrap-sleeping-manticore-reservation.json').read_text())
        native, actor_ids = self.compare_sleeping_manticore(reservation)
        manticore = bytes.fromhex(native['state']['records'][str(actor_ids[0])])
        final_data = bytes.fromhex(native['state']['data'])
        self.assertEqual(len(native['randomDraws']), 2)
        self.assertEqual(native['messages'], ['The Goblin hits you!', 'You are vulnerable to the attack!'])
        self.assertEqual(struct.unpack_from('<H', manticore, 10)[0] & 1, 0)
        self.assertEqual(struct.unpack_from('<I', manticore, 14)[0], 0x66)
        self.assertEqual(struct.unpack_from('<I', final_data, 0x3cfa)[0], 0x66)
        print('PASS reserved adjacent Manticore bit9 no-wake callback before due Goblin activity.')

    def test_sleeping_manticore_random_wake_callbacks(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-near-wrap-sleeping-manticore-wake-roll-reservation.json').read_text())
        native, actor_ids = self.compare_sleeping_manticore(reservation)
        actor = bytes.fromhex(native['state']['records'][str(actor_ids[0])])
        final_data = bytes.fromhex(native['state']['data'])
        self.assertEqual([(draw['bound'], draw['value']) for draw in native['randomDraws'][:2]], [(2, 1), (3, 2)])
        self.assertEqual(len(native['randomDraws']), 14)
        self.assertEqual(native['messages'], ['The Manticore attacks you 6 times and tailspikes hit you 6 times!', 'You are vulnerable to the attack!'])
        self.assertTrue(struct.unpack_from('<H', actor, 10)[0] & 1)
        self.assertEqual(struct.unpack_from('<I', actor, 14)[0], 0x34)
        self.assertEqual(struct.unpack_from('<I', final_data, 0x3cfa)[0], 0x34)
        print('PASS reserved in-range Manticore wakes on the first wrapped tick and tailspikes on its due turn with native RNG order.')

    def compare_sleeping_manticore(self, reservation):
        traces = json.loads(gzip.decompress((ROOT / reservation['baseEvidence']).read_bytes()))['traces']
        trace = traces[reservation['baseTraceIndex']]
        state = dict(trace['before']); state['records'] = dict(state['records'])
        data = bytearray.fromhex(state['data'])
        registry = struct.unpack_from('<H', data, 0x4eba)[0]
        roster = bytes.fromhex(state['records'][str(registry)])
        actor_ids = [struct.unpack_from('<H', roster, 4 + index * 2)[0]
                     for index in range(struct.unpack_from('<H', roster)[0])]
        for index, actor_id in enumerate(actor_ids):
            actor = bytearray.fromhex(state['records'][str(actor_id)])
            if index == 0:
                actor[10] &= 0xfe
                if 'manticoreNoWakeFlag' in reservation['transform']:
                    flags = struct.unpack_from('<H', actor, 10)[0] | int(reservation['transform']['manticoreNoWakeFlag'], 16)
                    struct.pack_into('<H', actor, 10, flags)
                actor[23], actor[22] = reservation['transform']['manticorePosition']
                struct.pack_into('<I', actor, 14, int(reservation['transform']['manticoreNextAction'], 16))
                self.assertEqual(actor[1], 55)
            elif index == reservation['transform']['goblinIndex']:
                actor[10] |= 1
                actor[23], actor[22] = reservation['transform']['goblinPosition']
                struct.pack_into('<I', actor, 14, int(reservation['transform']['goblinNextAction'], 16))
            else:
                actor[10] &= 0xfe
                struct.pack_into('<I', actor, 14, int(reservation['transform']['otherActorsNextAction'], 16))
            state['records'][str(actor_id)] = actor.hex()
        struct.pack_into('<I', data, 0x3cfa, int(reservation['transform']['worldClock'], 16))
        if 'randomSeed' in reservation['transform']:
            struct.pack_into('<I', data, 0x4eb2, int(reservation['transform']['randomSeed'], 16))
        data[0x4d1d], data[0x4d1c] = reservation['transform']['playerPosition']
        if reservation['transform'].get('blockSight'):
            actor_x, actor_y = actor[23], actor[22]
            player_x, player_y = reservation['transform']['playerPosition']
            for x in range(actor_x + 1, player_x):
                data[0xce2 + (player_y * 64 + x) * 3] = 0
        struct.pack_into('<H', data, 0x4d20, reservation['transform']['nearbyRadius'])
        player_cell = 0xce3 + (data[0x4d1c] * 64 + data[0x4d1d]) * 3
        if reservation['transform']['playerCellSeen']:
            data[player_cell] |= 4
        data[0x4eb6] = 1; state['data'] = data.hex()
        native, _ = self.compare(dict(state=state, input=dict(
            elapsed=reservation['transform']['elapsed'], stop=reservation['transform']['stopOnActivity'])),
            allowed_data_differences=(0x4142,))
        return native, actor_ids

    def test_player_expiry_native_stat_callbacks_one_through_seven(self):
        for effect_type in (*range(1, 8), 10, 11, 12):
            for delta, flags in ((0, 0), (1, 1), (0x7fff, 2), (0x8000, 4),
                                 (0xffff, 8), (5, 0xffff)):
                with self.subTest(effect_type=effect_type, delta=delta, flags=flags):
                    state = dict(self.traces[0]['before'])
                    data = bytearray.fromhex(state['data'])
                    data[0x4c57], data[0x4c58] = 4, 9
                    struct.pack_into('<5H', data, 0x4e1e, 1, effect_type, delta & 0xffff, flags, 0x4321)
                    state['data'] = data.hex()
                    self.compare(dict(state=state, input=dict(elapsed=600, stop=False)))

    def test_player_stat_expiry_callbacks_on_reserved_heldout_floor(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-held-out-reservation.json').read_text())
        build = reservation['builds'][0]
        floor = reservation['floors'][0]
        setup = step(dict(operation='construct-dungeon', input=dict(seed=reservation['seeds'][0], floor=floor,
            difficulty=reservation['difficulties'][0], attributes=build['attributes'], purchases=0,
            purpose='held-out-validation')))
        self.assertEqual(setup['provenance'], 'reserved-held-out-prepared-setup')
        base = setup['state']
        for effect_type in (*range(1, 8), 10, 11, 12):
            with self.subTest(effect_type=effect_type):
                state = dict(base)
                data = bytearray.fromhex(state['data'])
                data[0x4d1c:0x4d1e] = data[0x3d92 + floor * 36:0x3d94 + floor * 36]
                data[0x4eb6] = 1
                data[0x4c52:0x4c59] = bytes(7)
                for offset in (0x504, 0x506, 0x4154, 0x4de0, 0x4ce6):
                    struct.pack_into('<H', data, offset, 0)
                struct.pack_into('<5H', data, 0x4e1e, 1, effect_type, 2 if effect_type & 1 else 0xfffe,
                                 (1, 2, 4, 8)[effect_type % 4], 0xabcd)
                state['data'] = data.hex()
                self.compare(dict(state=state, input=dict(elapsed=600, stop=False)))

    def test_world_spell_learning_on_reserved_heldout_prepared_state(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-held-out-reservation.json').read_text())
        build = reservation['builds'][0]
        floor = reservation['floors'][0]
        setup = turn_driver.step(dict(operation='construct-dungeon', input=dict(seed=reservation['seeds'][0], floor=floor,
            difficulty=reservation['difficulties'][0], attributes=build['attributes'], purchases=0,
            purpose='held-out-validation')))
        self.assertEqual(setup['provenance'], 'reserved-held-out-prepared-setup')
        state = dict(setup['state'])
        data = bytearray.fromhex(state['data'])
        data[0x4d1c:0x4d1e] = data[0x3d92 + floor * 36:0x3d94 + floor * 36]
        data[0x4eb6] = 1
        data[0x4c56:0x4c59] = bytes((11, 4, 9))
        for offset in (0x504, 0x506, 0x4154, 0x4de0): struct.pack_into('<H', data, offset, 0)
        struct.pack_into('<5H', data, 0x4de0, 1, 0x68, 0, 0x9876, 0xabcd)
        state['data'] = data.hex()
        self.compare(dict(state=state, input=dict(elapsed=1, stop=False)))

    def test_world_effect_69_index_zero_uses_native_healing_dispatch(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-effect-69-heal-held-out-reservation.json').read_text())
        source = self.traces[0]['before']
        draws = 0
        for case in reservation['cases']:
            with self.subTest(case=case['id']):
                state = dict(source)
                state['records'] = dict(source['records'])
                data = bytearray.fromhex(source['data'])
                struct.pack_into('<hh', data, 0x4cfc, case['health'], case['maximum'])
                data[0xb6] = int(case['animation'])
                struct.pack_into('<5H', data, 0x4de0, 1, 0x69, 0, 0, 0)
                state['data'] = data.hex()
                input_state = dict(elapsed=600, stop=False)
                if case['animation']:
                    input_state['animationClockCentiseconds'] = list(range(0, 102400, 100))
                native, _ = self.compare(dict(state=state, input=input_state))
                draws += len(native['randomDraws'])
                after = bytes.fromhex(native['state']['data'])
                self.assertLessEqual(struct.unpack_from('<h', after, 0x4cfc)[0], case['maximum'])
                self.assertIn('You feel healthier!', ' '.join(native['messages']))
        self.assertEqual(len(reservation['cases']), 4)
        print(f"PASS held-out world-effect 0x69/index0: 4 states, {draws} ordered RNG draws, native/managed parity.")

    def test_world_effect_69_index_14_uses_native_healing_dispatch(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-effect-69-heal-index-14-held-out-reservation.json').read_text())
        self.assertEqual(reservation['status'], 'validated')
        source = self.traces[0]['before']
        draws = 0
        for case in reservation['cases']:
            with self.subTest(case=case['id']):
                state = dict(source)
                state['records'] = dict(source['records'])
                data = bytearray.fromhex(source['data'])
                struct.pack_into('<hh', data, 0x4cfc, case['health'], case['maximum'])
                data[0xb6] = int(case['animation'])
                struct.pack_into('<5H', data, 0x4de0, 1, 0x69, 0x0e, 0, 0)
                state['data'] = data.hex()
                input_state = dict(elapsed=600, stop=False)
                if case['animation']:
                    input_state['animationClockCentiseconds'] = list(range(0, 102400, 100))
                native, _ = self.compare(dict(state=state, input=input_state))
                draws += len(native['randomDraws'])
                after = bytes.fromhex(native['state']['data'])
                self.assertLessEqual(struct.unpack_from('<h', after, 0x4cfc)[0], case['maximum'])
                self.assertIn('You feel healthier!', ' '.join(native['messages']))
        self.assertEqual(len(reservation['cases']), 4)
        print(f"PASS held-out world-effect 0x69/index0e: 4 states, {draws} ordered RNG draws, native/managed parity.")

    def test_world_effect_69_index_1e_uses_native_full_heal_dispatch(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-effect-69-index-1e-held-out-reservation.json').read_text())
        self.assertEqual(reservation['status'], 'validated')
        source = self.traces[0]['before']
        draws = 0
        for case in reservation['cases']:
            with self.subTest(case=case['id']):
                state = dict(source)
                state['records'] = dict(source['records'])
                data = bytearray.fromhex(source['data'])
                data[0x4c57:0x4c59] = bytes((4, 9))
                struct.pack_into('<H', data, 0x4eba, 0)
                struct.pack_into('<HH', data, 0x504, 0, 0)
                struct.pack_into('<hh', data, 0x4cfc, case['health'], case['maximum'])
                data[0xb6] = int(case['animation'])
                struct.pack_into('<5H', data, 0x4de0, 1, 0x69, 0x1e, 0, 0)
                state['data'] = data.hex()
                input_state = dict(elapsed=600, stop=False)
                if case['animation']:
                    input_state['animationClockCentiseconds'] = list(range(0, 102400, 100))
                native, _ = self.compare(dict(state=state, input=input_state))
                draws += len(native['randomDraws'])
                after = bytes.fromhex(native['state']['data'])
                baseline = dict(state)
                baseline_data = bytearray.fromhex(baseline['data'])
                struct.pack_into('<H', baseline_data, 0x4de0, 0)
                baseline['data'] = baseline_data.hex()
                baseline_native, _ = self.compare(dict(state=baseline, input=input_state))
                before_heal = struct.unpack_from('<h', bytes.fromhex(baseline_native['state']['data']), 0x4cfc)[0]
                percent = ((case['maximum'] * 100) & 0xffff) // 100
                self.assertEqual(struct.unpack_from('<h', after, 0x4cfc)[0],
                                 min(case['maximum'], before_heal + max(32, percent)))
                self.assertIn('You feel healthier!', ' '.join(native['messages']))
        self.assertEqual(len(reservation['cases']), 4)
        print(f"PASS held-out world-effect 0x69/index1e: 4 states, {draws} ordered RNG draws, native/managed parity.")

    def test_world_effect_69_index_1b_uses_native_sixty_percent_heal(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-effect-69-index-1b-held-out-reservation.json').read_text())
        self.assertEqual(reservation['status'], 'validated')
        source = self.traces[0]['before']
        draws = 0
        for case in reservation['cases']:
            with self.subTest(case=case['id']):
                state = dict(source)
                state['records'] = dict(source['records'])
                data = bytearray.fromhex(source['data'])
                data[0x4c57:0x4c59] = bytes((4, 9))
                struct.pack_into('<H', data, 0x4eba, 0)
                struct.pack_into('<HH', data, 0x504, 0, 0)
                struct.pack_into('<hh', data, 0x4cfc, case['health'], case['maximum'])
                data[0xb6] = int(case['animation'])
                struct.pack_into('<5H', data, 0x4de0, 1, 0x69, 0x1b, 0, 0)
                state['data'] = data.hex()
                input_state = dict(elapsed=600, stop=False)
                if case['animation']:
                    input_state['animationClockCentiseconds'] = list(range(0, 102400, 100))
                native, _ = self.compare(dict(state=state, input=input_state))
                draws += len(native['randomDraws'])
                after = bytes.fromhex(native['state']['data'])
                baseline = dict(state)
                baseline_data = bytearray.fromhex(baseline['data'])
                struct.pack_into('<H', baseline_data, 0x4de0, 0)
                baseline['data'] = baseline_data.hex()
                baseline_native, _ = self.compare(dict(state=baseline, input=input_state))
                before_heal = struct.unpack_from('<h', bytes.fromhex(baseline_native['state']['data']), 0x4cfc)[0]
                percent = ((case['maximum'] * 60) & 0xffff) // 100
                self.assertEqual(struct.unpack_from('<h', after, 0x4cfc)[0],
                                 min(case['maximum'], before_heal + max(24, percent)))
                self.assertIn('You feel healthier!', ' '.join(native['messages']))
        self.assertEqual(len(reservation['cases']), 4)
        print(f"PASS held-out world-effect 0x69/index1b: 4 states, {draws} ordered RNG draws, native/managed parity.")

    def test_world_effect_69_index_02_starts_light_target(self):
        state = dict(self.traces[0]['before'])
        state['records'] = dict(state['records'])
        data = bytearray.fromhex(state['data'])
        for offset in (0x504, 0x506, 0x4154, 0x4de0, 0x4ce6, 0x4eba):
            struct.pack_into('<H', data, offset, 0)
        for index in (2, 3, 6, 7, 13, 15, 16, 23, 24, 28, 29, 31, 33, 34, 35):
            with self.subTest(index=index):
                case = dict(state)
                case_data = bytearray(data)
                struct.pack_into('<5H', case_data, 0x4de0, 1, 0x69, index, 0, 0)
                case['data'] = case_data.hex()
                native, managed = self.compare(dict(state=case, input=dict(elapsed=600, stop=False)))
                after = bytes.fromhex(managed['state']['data'])
                self.assertEqual(struct.unpack_from('<H', after, 0x4eac)[0], struct.unpack_from('<H', bytes.fromhex(case['data']), 0x3d74)[0])
                self.assertEqual(struct.unpack_from('<H', after, 0x32a)[0], 0x29)
                self.assertEqual(struct.unpack_from('<H', after, 0x830)[0], index)
                self.assertEqual(struct.unpack_from('<H', after, 0x98)[0], 6)
                self.assertIn('Command Pending: Magic Spell', ' '.join(native['messages']))

    def test_world_effect_69_queued_target_promotes_after_active_effect(self):
        source = self.traces[0]['before']
        for index in (2, 3, 6, 7, 13, 15, 16, 23, 24, 28, 29, 31, 33, 34, 35):
            with self.subTest(index=index):
                state = dict(source); state['records'] = dict(source['records'])
                data = bytearray.fromhex(source['data'])
                for offset in (0x504, 0x506, 0x4154, 0x4de0, 0x4ce6, 0x4e1e, 0x508):
                    struct.pack_into('<H', data, offset, 0)
                struct.pack_into('<5H', data, 0x4de0, 1, 0x90, 0, 0, 0)
                handle = state['nextHandle']; state['nextHandle'] += 2
                struct.pack_into('<H', data, 0x4154, handle)
                state['records'][str(handle)] = struct.pack('<HH5H', 1, 1, 1, 0x69, index, 0, 0).hex()
                state['data'] = data.hex()
                first_native, _ = self.compare(dict(state=state, input=dict(elapsed=600, stop=False)))
                self.assertEqual(struct.unpack_from('<5H', bytes.fromhex(first_native['state']['data']), 0x4de0), (1, 0x69, index, 0, 0))
                native, managed = self.compare(dict(state=first_native['state'], input=dict(elapsed=600, stop=False)))
                after = bytes.fromhex(managed['state']['data'])
                self.assertEqual(struct.unpack_from('<H', after, 0x830)[0], index)
                self.assertEqual(struct.unpack_from('<H', after, 0x32a)[0], 0x29)
                self.assertEqual(struct.unpack_from('<H', after, 0x98)[0], 6)
                self.assertIn('Command Pending: Magic Spell', ' '.join(native['messages']))

    def test_world_effect_69_target_phase_transition_refuses_atomically(self):
        for phase in (0, 2):
            with self.subTest(phase=phase):
                state = dict(self.traces[0]['before'])
                state['records'] = dict(state['records'])
                data = bytearray.fromhex(state['data'])
                for offset in (0x504, 0x506, 0x4154, 0x4de0, 0x4ce6, 0x4eba):
                    struct.pack_into('<H', data, offset, 0)
                data[0x4eb6] = phase
                struct.pack_into('<5H', data, 0x4de0, 1, 0x69, 3, 0, 0)
                state['data'] = data.hex()
                result = self.managed_step(dict(state=state, input=dict(elapsed=600, stop=False)))
                expected = ('World-effect target mode transition from the current phase needs recovery' if phase == 0 else
                            'Phase-two target transition requires closing the active merchant at the current tile.')
                self.assertIn(expected, result['unsupported'])
                self.assertEqual(result['state'], state)

    def test_world_effect_69_target_from_phase_03_restores_view(self):
        state = dict(self.traces[0]['before'])
        state['records'] = dict(state['records'])
        data = bytearray.fromhex(state['data'])
        for offset in (0x504, 0x506, 0x4154, 0x4de0, 0x4ce6, 0x4eba):
            struct.pack_into('<H', data, offset, 0)
        data[0x4eb6] = 3
        for offset, value in ((0x495a, 3), (0x4ce2, 4), (0x4d68, 20), (0x495e, 20)):
            struct.pack_into('<H', data, offset, value)
        struct.pack_into('<5H', data, 0x4de0, 1, 0x69, 3, 0, 0)
        state['data'] = data.hex()
        native, managed = self.compare(dict(state=state, input=dict(elapsed=600, stop=False)))
        after = bytes.fromhex(managed['state']['data'])
        self.assertEqual(after[0x4eb6], 1)
        self.assertEqual(struct.unpack_from('<H', after, 0x3d84)[0], 3)
        self.assertEqual(struct.unpack_from('<H', after, 0x4be8)[0], 4)
        self.assertEqual(struct.unpack_from('<H', after, 0x3cf6)[0], 24)
        self.assertEqual(struct.unpack_from('<H', after, 0x4dde)[0], 23)

    def test_world_effect_69_index_01_reveals_floor_objects(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-effect-69-index-01-held-out-reservation.json').read_text())
        self.assertEqual(reservation['status'], 'validated')
        source = self.traces[0]['before']; draws = 0
        for case in reservation['cases']:
            with self.subTest(case=case['id']):
                state = dict(source); state['records'] = dict(source['records'])
                data = bytearray.fromhex(state['data'])
                width, height = struct.unpack_from('<HH', data, 0x480)
                for y in range(height):
                    for x in range(width):
                        cell = 0xce2 + (y * 64 + x) * 3
                        if case['clearDetectedFlags']: data[cell + 1] &= ~2
                        if case['clearObjectCells']: data[cell + 2] = 0
                struct.pack_into('<H', data, 0x4154, 0)
                struct.pack_into('<5H', data, 0x4de0, 0, 0, 0, 0, 0)
                if case['queued']:
                    handle = state['nextHandle']; state['nextHandle'] += 2
                    struct.pack_into('<H', data, 0x4154, handle)
                    state['records'][str(handle)] = struct.pack('<HH5H', 1, 1, 1, 0x69, 1, 0, 0).hex()
                else:
                    struct.pack_into('<5H', data, 0x4de0, 1, 0x69, 1, 0, 0)
                state['data'] = data.hex()
                native, _ = self.compare(dict(state=state, input=dict(elapsed=case['elapsed'], stop=False)))
                draws += len(native['randomDraws'])
                after = bytes.fromhex(native['state']['data'])
                self.assertEqual(struct.unpack_from('<H', after, 0x4de0)[0], 0)
                self.assertTrue(native['messages'])
        print(f"PASS held-out world-effect 0x69/index1: {len(reservation['cases'])} active/queued map cases, {draws} ordered RNG draws.")

    def test_world_effect_69_index_1a_begins_rune_return(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-effect-69-index-1a-held-out-reservation.json').read_text())
        self.assertEqual(reservation['status'], 'validated')
        source = self.traces[0]['before']; draws = 0
        for case in reservation['cases']:
            with self.subTest(case=case['id']):
                state = dict(source); state['records'] = dict(source['records'])
                data = bytearray.fromhex(state['data'])
                struct.pack_into('<H', data, 0x4154, 0)
                struct.pack_into('<5H', data, 0x4de0, 0, 0, 0, 0, 0)
                struct.pack_into('<H', data, 0x4ce6, 0)
                struct.pack_into('<5H', data, 0x4e1e, 0, 0, 0, 0, 0)
                struct.pack_into('<H', data, 0x508, 0)
                if case['queued']:
                    struct.pack_into('<5H', data, 0x4de0, 1, 0x90, 0, 0, 0)
                    handle = state['nextHandle']; state['nextHandle'] += 2
                    struct.pack_into('<H', data, 0x4154, handle)
                    state['records'][str(handle)] = struct.pack('<HH5H', 1, 1, 1, 0x69, 0x1a, 0, 0).hex()
                else:
                    struct.pack_into('<5H', data, 0x4de0, 1, 0x69, 0x1a, 0, 0)
                state['data'] = data.hex()
                native, managed = self.compare(dict(state=state, input=dict(elapsed=case['elapsed'], stop=False)))
                draws += len(native['randomDraws'])
                if case['queued']:
                    promoted = bytes.fromhex(native['state']['data'])
                    self.assertEqual(struct.unpack_from('<5H', promoted, 0x4de0), (1, 0x69, 0x1a, 0, 0))
                    native, managed = self.compare(
                        dict(state=native['state'], input=dict(elapsed=case['elapsed'], stop=False)),
                        dict(state=managed['state'], input=dict(elapsed=case['elapsed'], stop=False)))
                    draws += len(native['randomDraws'])
                after = bytes.fromhex(native['state']['data'])
                self.assertEqual(struct.unpack_from('<H', after, 0x508)[0], 1)
                duration, effect_type = struct.unpack_from('<HH', after, 0x4e1e)
                self.assertIn(duration, (1, 2)); self.assertEqual(effect_type, 127)
                self.assertTrue(native['messages'])
        print(f"PASS held-out world-effect 0x69/index1a: active and two-step queued Rune initiation, {draws} ordered RNG draws.")

    def test_world_effect_69_index_09_reveals_traps(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-effect-69-index-09-held-out-reservation.json').read_text())
        self.assertEqual(reservation['status'], 'validated')
        source = self.traces[0]['before']; draws = 0
        for case in reservation['cases']:
            with self.subTest(case=case['id']):
                state = dict(source); state['records'] = dict(source['records'])
                data = bytearray.fromhex(state['data'])
                struct.pack_into('<I', data, 0x4eb2, case['seed'])
                struct.pack_into('<5H', data, 0x4de0, 1, 0x69, 9, 0, 0)
                state['data'] = data.hex()
                native, _ = self.compare(dict(state=state, input=dict(elapsed=case['elapsed'], stop=False)))
                draws += len(native['randomDraws'])
                after = bytes.fromhex(native['state']['data'])
                self.assertEqual(struct.unpack_from('<H', after, 0x4de0)[0], 0)
                self.assertIn('trap', ' '.join(native['messages']).lower())
        print(f"PASS held-out world-effect 0x69/index9: {len(reservation['cases'])} RNG states, {draws} ordered RNG draws.")

    def test_world_effect_69_index_0b_applies_levitation(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-effect-69-index-0b-held-out-reservation.json').read_text())
        self.assertEqual(reservation['status'], 'validated')
        source = self.traces[0]['before']; draws = 0
        for case in reservation['cases']:
            with self.subTest(case=case['id']):
                state = dict(source); state['records'] = dict(source['records'])
                data = bytearray.fromhex(state['data'])
                struct.pack_into('<H', data, 0x4d04, case['playerLevel'])
                struct.pack_into('<h', data, 0x492e, case['initialLevitationResistance'])
                struct.pack_into('<5H', data, 0x4de0, 1, 0x69, 0x0b, 0, 0)
                state['data'] = data.hex()
                native, _ = self.compare(dict(state=state, input=dict(elapsed=case['elapsed'], stop=False)))
                draws += len(native['randomDraws'])
                after = bytes.fromhex(native['state']['data'])
                self.assertEqual(struct.unpack_from('<H', after, 0x4de0)[0], 0)
                expected_resistance = ((case['initialLevitationResistance'] + 1 + 0x8000) & 0xffff) - 0x8000
                self.assertEqual(struct.unpack_from('<h', after, 0x492e)[0], expected_resistance)
                duration, effect_type = struct.unpack_from('<HH', after, 0x4e1e)
                self.assertEqual((duration, effect_type), (15, 62))
                self.assertTrue(native['messages'])
        print(f"PASS held-out world-effect 0x69/index0b: {len(reservation['cases'])} levitation strata, {draws} ordered RNG draws.")

    def test_world_effect_69_index_04_uses_phase_door(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-effect-69-index-04-held-out-reservation.json').read_text())
        self.assertEqual(reservation['status'], 'validated')
        source = self.traces[0]['before']; draws = 0
        for case in reservation['cases']:
            with self.subTest(case=case['id']):
                state = dict(source); state['records'] = dict(source['records'])
                data = bytearray.fromhex(state['data'])
                original = bytes((data[0x4d1d], data[0x4d1c]))
                struct.pack_into('<I', data, 0x4eb2, case['seed'])
                struct.pack_into('<5H', data, 0x4de0, 1, 0x69, 4, 0, 0)
                state['data'] = data.hex()
                native, _ = self.compare(dict(state=state, input=dict(elapsed=case['elapsed'], stop=False)),
                                          allowed_data_differences=(0x4140, 0x4141, 0x4142, 0x4143))
                draws += len(native['randomDraws'])
                after = bytes.fromhex(native['state']['data'])
                self.assertNotEqual((after[0x4d1d], after[0x4d1c]), original)
                self.assertEqual(struct.unpack_from('<H', after, 0x4de0)[0], 0)
        print(f"PASS held-out world-effect 0x69/index4: {len(reservation['cases'])} Phase Door destinations, {draws} ordered RNG draws.")

    def test_world_effect_69_index_05_applies_shield_with_native_cap_and_animation(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-effect-69-index-05-held-out-reservation.json').read_text())
        self.assertIn(reservation['status'], ('reserved-not-run', 'validated'))
        source = self.traces[0]['before']; draws = 0
        for case in reservation['cases']:
            with self.subTest(case=case['id']):
                state = dict(source); state['records'] = dict(source['records'])
                data = bytearray.fromhex(state['data'])
                struct.pack_into('<I', data, 0x4eb2, case['seed'])
                data[0xb6] = int(case['animation'])
                data[0x4eb6] = 1
                struct.pack_into('<5H', data, 0x4de0, 1, 0x69, 5, 0, 0)
                struct.pack_into('<5H', data, 0x4e1e, 1000 if case['layers'] else 0, 3 if case['layers'] else 0, 0xfffa, 0, 0)
                if case['queuedLayers']:
                    handle = state['nextHandle']; state['nextHandle'] += 2
                    struct.pack_into('<H', data, 0x4ce6, handle)
                    entries = b''.join(struct.pack('<5H', 500, 3, 0xfffa, 0, 0) for _ in range(case['queuedLayers']))
                    state['records'][str(handle)] = (struct.pack('<HH', case['queuedLayers'], case['queuedLayers']) + entries).hex()
                else:
                    struct.pack_into('<H', data, 0x4ce6, 0)
                state['data'] = data.hex()
                clock = [(case['start'] + index * case['step']) % 8640000 for index in range(100)]
                native, _ = self.compare(dict(state=state, input=dict(elapsed=600, stop=False,
                    animationClockCentiseconds=clock)), allowed_data_differences=(0x4140, 0x4141, 0x4142, 0x4143))
                draws += len(native['randomDraws'])
                after = bytes.fromhex(native['state']['data'])
                self.assertEqual(struct.unpack_from('<H', after, 0x4de0)[0], 0)
                self.assertEqual(struct.unpack_from('<H', after, 0x4d0e)[0],
                                 (struct.unpack_from('<H', data, 0x4d0e)[0] + (0 if case['layers'] + case['queuedLayers'] >= 5 else 6)) & 0xffff)
                duration, effect_type, parameter = struct.unpack_from('<3H', after, 0x4e1e)
                actual_layers = int(duration != 0 and effect_type == 3 and parameter == 0xfffa)
                queue_handle = struct.unpack_from('<H', after, 0x4ce6)[0]
                if queue_handle:
                    queue = bytes.fromhex(native['state']['records'][str(queue_handle)])
                    count = struct.unpack_from('<H', queue)[0]
                    actual_layers += sum(struct.unpack_from('<5H', queue, 4 + i * 10)[1:3] == (3, 0xfffa) for i in range(count))
                if case['layers'] + case['queuedLayers'] < 5:
                    self.assertEqual(actual_layers, case['layers'] + case['queuedLayers'] + 1)
                    self.assertIn('You feel protected!', ' '.join(native['messages']))
                else:
                    self.assertEqual(actual_layers, case['layers'] + case['queuedLayers'])
                    self.assertIn('Nothing happens...', ' '.join(native['messages']))
        self.assertEqual(len(reservation['cases']), 4)
        print(f"PASS held-out world-effect 0x69/index5: {len(reservation['cases'])} layer/animation cases, {draws} ordered RNG draws.")

    def test_world_effect_69_index_08_applies_detect_monsters(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-effect-69-index-08-held-out-reservation.json').read_text())
        self.assertIn(reservation['status'], ('reserved-not-run', 'validated'))
        source = self.traces[0]['before']; draws = 0
        for case in reservation['cases']:
            with self.subTest(case=case['id']):
                state = dict(source); state['records'] = dict(source['records'])
                data = bytearray.fromhex(state['data'])
                struct.pack_into('<I', data, 0x4eb2, case['seed'])
                data[0x4c57:0x4c59] = bytes((4, 9))
                struct.pack_into('<H', data, 0x4eba, 0)
                struct.pack_into('<H', data, 0x4942, case['initialMonsterResistance'] & 0xffff)
                struct.pack_into('<5H', data, 0x4e1e, *(case['current'] or [0, 0, 0, 0, 0]))
                struct.pack_into('<H', data, 0x4ce6, 0)
                prior_count = int(case['current'] is not None)
                if case['pending']:
                    handle = state['nextHandle']; state['nextHandle'] += 2
                    struct.pack_into('<H', data, 0x4ce6, handle)
                    prior_count += len(case['pending'])
                    record = struct.pack('<HH', len(case['pending']), len(case['pending'])) + b''.join(
                        struct.pack('<5H', *effect) for effect in case['pending'])
                    state['records'][str(handle)] = record.hex()
                struct.pack_into('<5H', data, 0x4de0, 1, 0x69, 8, 0, 0)
                state['data'] = data.hex()
                native, _ = self.compare(dict(state=state, input=dict(elapsed=600, stop=False)))
                draws += len(native['randomDraws'])
                after = bytes.fromhex(native['state']['data'])
                expected_resistance = ((case['initialMonsterResistance'] + 1 + 0x8000) & 0xffff) - 0x8000
                self.assertEqual(struct.unpack_from('<h', after, 0x4942)[0], expected_resistance)
                self.assertEqual(struct.unpack_from('<H', after, 0x4de0)[0], 0)
                effects = []
                current = struct.unpack_from('<5H', after, 0x4e1e)
                if current[0]: effects.append(current)
                handle = struct.unpack_from('<H', after, 0x4ce6)[0]
                if handle:
                    queue = bytes.fromhex(native['state']['records'][str(handle)])
                    count = struct.unpack_from('<H', queue)[0]
                    effects.extend(struct.unpack_from('<5H', queue, 4 + index * 10) for index in range(count))
                detect_count = sum(effect[1:3] == (93, 0xffff) for effect in effects)
                self.assertEqual(detect_count, prior_count + 1)
        self.assertEqual(len(reservation['cases']), 4)
        print(f"PASS held-out world-effect 0x69/index8: {len(reservation['cases'])} resistance/queue cases, {draws} ordered RNG draws.")

    def test_world_effect_69_indices_12_through_16_apply_resistances(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-effect-69-index-12-16-held-out-reservation.json').read_text())
        self.assertIn(reservation['status'], ('reserved-not-run', 'validated'))
        draws = 0
        for case in reservation['cases']:
            with self.subTest(case=case['id']):
                state = dict(self.traces[0]['before']); state['records'] = dict(state['records'])
                data = bytearray.fromhex(state['data'])
                data[0x4c57:0x4c59] = bytes((4, 9))
                struct.pack_into('<H', data, 0x4eba, 0)
                struct.pack_into('<H', data, 0x4154, 0)
                struct.pack_into('<H', data, 0x4ce6, 0)
                struct.pack_into('<5H', data, 0x4e1e, 0, 0, 0, 0, 0)
                struct.pack_into('<H', data, 0x4d04, 7)
                index = case['callback'] - 18
                struct.pack_into('<h', data, 0x4918 + index * 2, case['resistance'])
                struct.pack_into('<I', data, 0x4eb2, case['seed'])
                data[0xb6] = int(case['animation']); data[0x4eb6] = 1
                struct.pack_into('<5H', data, 0x4de0, 1, 0x69, case['callback'], 0, 0)
                state['data'] = data.hex()
                input_state = dict(elapsed=600, stop=False)
                allowed = ()
                if case['animation']:
                    input_state['animationClockCentiseconds'] = [0, 100, 200]
                    allowed = (0x4140, 0x4141, 0x4142, 0x4143)
                native, _ = self.compare(dict(state=state, input=input_state), allowed_data_differences=allowed)
                draws += len(native['randomDraws'])
                after = bytes.fromhex(native['state']['data'])
                self.assertEqual(struct.unpack_from('<H', after, 0x4de0)[0], 0)
                duration, effect_type, parameter = struct.unpack_from('<3H', after, 0x4e1e)
                self.assertEqual((duration, effect_type, parameter), (17, 35 + index, 0xffff))
        self.assertEqual(draws, sum(300 for case in reservation['cases'] if case['animation']))
        print(f"PASS held-out world-effect 0x69/index12-16: {len(reservation['cases'])} resistance slots, {draws} ordered animation RNG draws.")

    def test_world_effect_69_index_0c_clears_timed_poison(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-effect-69-index-0c-held-out-reservation.json').read_text())
        self.assertEqual(reservation['status'], 'validated')
        draws = 0
        for case in reservation['cases']:
            with self.subTest(case=case['id']):
                state = dict(self.traces[0]['before'])
                state['records'] = dict(state['records'])
                data = bytearray.fromhex(state['data'])
                data[0x4c57:0x4c59] = bytes((4, 9))
                struct.pack_into('<H', data, 0x4eba, 0)
                struct.pack_into('<5H', data, 0x4de0, 1, 0x69, 0x0c, 0, 0)
                data[0xb6] = int(case['animation'])
                timed_handles = []
                for pointer, entries in ((0x506, case['fast']), (0x504, case['slow'])):
                    if not entries:
                        continue
                    handle = state['nextHandle']
                    state['nextHandle'] += 2
                    timed_handles.append(str(handle))
                    struct.pack_into('<H', data, pointer, handle)
                    state['records'][str(handle)] = (struct.pack('<HH', len(entries), len(entries)) + b''.join(
                        struct.pack('<5H', *entry) for entry in entries)).hex()
                state['data'] = data.hex()
                input_state = dict(elapsed=600, stop=False)
                if case['animation']:
                    input_state['animationClockCentiseconds'] = list(range(0, 102400, 100))
                native, _ = self.compare(dict(state=state, input=input_state), allowed_timed_tail_records=timed_handles)
                draws += len(native['randomDraws'])
                after = bytes.fromhex(native['state']['data'])
                self.assertEqual(struct.unpack_from('<H', after, 0x4de0)[0], 0)
                for pointer in (0x506, 0x504):
                    handle = struct.unpack_from('<H', after, pointer)[0]
                    if handle:
                        record = bytes.fromhex(native['state']['records'][str(handle)])
                        count = struct.unpack_from('<H', record)[0]
                        self.assertNotIn(32, [struct.unpack_from('<H', record, 6 + index * 10)[0] for index in range(count)])
        self.assertEqual(len(reservation['cases']), 4)
        print(f"PASS held-out world-effect 0x69/index0c: 4 queue layouts, {draws} ordered RNG draws, native/managed parity.")

    def test_world_effect_6a_drains_experience_to_native_threshold(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-effect-6a-held-out-reservation.json').read_text())
        self.assertEqual(reservation['status'], 'validated')
        source = self.traces[0]['before']
        cases = reservation['cases'] + [{'id': 'effect-6a-level1-death-regression', 'level': 1, 'experience': 0}]
        for case in cases:
            for parameter, arg0, arg1 in ((0, 0, 0), (0xffff, 0x8000, 0xffff)):
                with self.subTest(case=case['id'], args=(parameter, arg0, arg1)):
                    state = dict(source)
                    state['records'] = dict(source['records'])
                    data = bytearray.fromhex(source['data'])
                    data[0x4c57:0x4c59] = bytes((4, 9))
                    struct.pack_into('<H', data, 0x4eba, 0)
                    struct.pack_into('<H', data, 0x4d04, case['level'])
                    struct.pack_into('<II', data, 0x4d06, case['experience'], case['experience'])
                    struct.pack_into('<5H', data, 0x4de0, 1, 0x6a, parameter, arg0, arg1)
                    state['data'] = data.hex()
                    native, _ = self.compare(dict(state=state, input=dict(elapsed=600, stop=False)))
                    after = bytes.fromhex(native['state']['data'])
                    self.assertEqual(struct.unpack_from('<H', after, 0x4de0)[0], 0)
                    self.assertEqual(struct.unpack_from('<H', after, 0x4d04)[0], case['level'])
                    if case['level'] == 1:
                        self.assertEqual(after[0x4eb6], 4)
                    else:
                        factor = ((struct.unpack_from('<H', data, 0x4c60)[0] - 1) *
                                  struct.unpack_from('<H', data, 0xae)[0]) & 0xffff
                        threshold = (factor + 30) & 0xffff
                        for _ in range(case['level'] - 1):
                            threshold = (threshold << 1) & 0xffffffff
                        threshold = (threshold - ((factor + 40) & 0xffff)) & 0xffffffff
                        self.assertEqual(struct.unpack_from('<I', after, 0x4d06)[0], (threshold + 1) & 0xffffffff)
        self.assertEqual(len(reservation['cases']), 4)

    def test_world_effect_90_expiry_is_noop_for_varied_parameters(self):
        for args in ((0, 0, 0), (1, 2, 3), (0xffff, 0x8000, 0xffff)):
          for queued in (False, True):
            with self.subTest(args=args, queued=queued):
                state = dict(self.traces[0]['before'])
                state['records'] = dict(state['records'])
                data = bytearray.fromhex(state['data'])
                struct.pack_into('<5H', data, 0x4de0, 1, 0x90, *args)
                if queued:
                    handle = state['nextHandle']
                    state['nextHandle'] += 2
                    struct.pack_into('<H', data, 0x4154, handle)
                    state['records'][str(handle)] = (struct.pack('<HH5H', 1, 1, 1, 0x90, *args)).hex()
                state['data'] = data.hex()
                native, _ = self.compare(dict(state=state, input=dict(elapsed=600, stop=False)))
                self.assertEqual(struct.unpack_from('<H', bytes.fromhex(native['state']['data']), 0x4de0)[0], int(queued))

    def test_world_resistance_effects_match_native(self):
        initial = self.traces[0]['before']
        extra_indices = {0x3d: 16, 0x3e: 11, 0x3f: 19, 0x46: 15, 0x47: 18, 0x48: 17, 0x49: 20, 0x5d: 21}
        for effect in (*range(0x23, 0x2e), *extra_indices):
            index = effect - 0x23 if effect <= 0x2d else extra_indices[effect]
            for current, delta in ((0, 1), (1, 0xffff), (-1, 0x8000)):
                for queued in (False, True):
                    with self.subTest(effect=effect, current=current, delta=delta, queued=queued):
                        state = dict(initial)
                        state['records'] = dict(initial['records'])
                        data = bytearray.fromhex(state['data'])
                        struct.pack_into('<h', data, 0x4918 + index * 2, current)
                        struct.pack_into('<5H', data, 0x4de0, 1, effect, delta, 0x8765, 0x4321)
                        if queued:
                            handle = state['nextHandle']
                            state['nextHandle'] += 2
                            struct.pack_into('<H', data, 0x4154, handle)
                            state['records'][str(handle)] = struct.pack('<HH5H', 1, 1, 1, effect, delta, 0x8765, 0x4321).hex()
                        state['data'] = data.hex()
                        self.compare(dict(state=state, input=dict(elapsed=600, stop=False)))

    def test_expiry_dispatch_epilogue_cases_are_general_noops(self):
        dispatch = json.loads((ROOT / 'analysis/recovery/episode-1-effect-dispatch.json').read_text())
        cases = [case['effect'] for case in dispatch['cases'] if case['target'] == '10e0']
        self.assertEqual(len(cases), 96)
        parameters = ((0, 0, 0), (1, 2, 3), (0xffff, 0x8000, 0xffff))
        for index, effect in enumerate(cases):
            args = parameters[index % len(parameters)]
            for mode, current_offset, queue_offset in (('world', 0x4de0, 0x4154), ('player', 0x4e1e, 0x4ce6)):
                for queued in (False, True):
                    with self.subTest(effect=effect, mode=mode, queued=queued, args=args):
                        state = dict(self.traces[0]['before'])
                        state['records'] = dict(state['records'])
                        data = bytearray.fromhex(state['data'])
                        struct.pack_into('<5H', data, current_offset, 1, effect, *args)
                        if queued:
                            handle = state['nextHandle']
                            state['nextHandle'] += 2
                            struct.pack_into('<H', data, queue_offset, handle)
                            state['records'][str(handle)] = struct.pack('<HH5H', 1, 1, 1, effect, *args).hex()
                        state['data'] = data.hex()
                        native, _ = self.compare(dict(state=state, input=dict(elapsed=600, stop=False)))
                        after = bytes.fromhex(native['state']['data'])
                        self.assertEqual(struct.unpack_from('<H', after, current_offset)[0], int(queued))

    def test_creature_cleanup_active_effect_matches_native(self):
        initial = self.traces[0]['before']
        registry = struct.unpack_from('<H', bytes.fromhex(initial['data']), 0x4eba)[0]
        target, other = struct.unpack_from('<2H', bytes.fromhex(initial['records'][str(registry)]), 4)
        for actors in ((), (other,), (other, other),
                       (target, other), (other, target)):
            for current_actor in (other, target):
                with self.subTest(actors=actors, current_actor=current_actor):
                    state = dict(self.traces[0]['before'])
                    state['records'] = dict(state['records'])
                    data = bytearray.fromhex(state['data'])
                    struct.pack_into('<H', data, 0x4154, 0)
                    struct.pack_into('<5H', data, 0x4de0, 0xfffe, 0x8c, current_actor, 7, 9)
                    if actors:
                        handle = state['nextHandle']
                        state['nextHandle'] += 2
                        struct.pack_into('<H', data, 0x4154, handle)
                        queue = struct.pack('<HH', len(actors), len(actors))
                        queue += b''.join(struct.pack('<5H', index + 3, 0x8d, actor, 11, 13)
                                          for index, actor in enumerate(actors))
                        state['records'][str(handle)] = queue.hex()
                    state['data'] = data.hex()
                    self.compare(dict(operation='creature-effect-cleanup', state=state,
                                      input=dict(actor=target)))

    def test_each_driver_continues_from_its_own_state_for_32_turns(self):
        visibility_calls = refresh_calls = invalidation_calls = status_calls = sound_calls = 0
        for index in (0, 1, 3):
            native_state = self.traces[index]['before']
            managed_state = native_state
            for action in range(32):
                with self.subTest(start=index, action=action):
                    turn = dict(elapsed=25, stop=False)
                    native, managed = self.compare(dict(state=native_state, input=turn),
                                                   dict(state=managed_state, input=turn))
                    visibility_calls += native['nativeVisibilityCalls']
                    refresh_calls += native['nativeActorRefreshCalls']
                    invalidation_calls += native['nativeInvalidationCalls']
                    status_calls += native['nativeStatusCalls']
                    sound_calls += native['nativeSoundCalls']
                    native_state, managed_state = native['state'], managed['state']
                    self.assertNotEqual(bytes.fromhex(native_state['data'])[0x4eb6], 4,
                                        'Existing creature continuation ended in player death')
        self.assertGreater(visibility_calls, 0, 'Native creature visibility routine was not exercised')
        self.assertGreater(refresh_calls, 0, 'Native actor refresh routine was not exercised')
        self.assertGreater(invalidation_calls, 0, 'Native tile invalidation routine was not exercised')
        self.assertGreater(status_calls, 0, 'Native status refresh routine was not exercised')
        self.assertGreater(sound_calls, 0, 'Native sound routine was not exercised')

    def test_legacy_opening_setup_matches_existing_oracle_without_writes(self):
        global DENY_EVIDENCE_WRITES
        script = ROOT / 'analysis/check_opening_world.py'
        # Preserve the legacy setup API while stopping before its explicit output block.
        scope = {'__file__': str(script), '__name__': 'opening_setup'}
        DENY_EVIDENCE_WRITES = True
        try:
            exec(compile(script.read_text(), str(script), 'exec'), scope)
        finally:
            DENY_EVIDENCE_WRITES = False
        expected = json.loads((ROOT / 'evidence/ghidra/opening-world-oracle-episode-1.json').read_text())
        self.assertEqual(scope['result'], expected)
        self.assertIs(scope['hook'].__globals__, scope)

    def test_second_area_setup_runs_without_writing_evidence(self):
        global DENY_EVIDENCE_WRITES
        script = ROOT / 'analysis/check_second_area.py'
        DENY_EVIDENCE_WRITES = True
        try:
            with contextlib.redirect_stdout(io.StringIO()):
                scope = runpy.run_path(str(script))
        finally:
            DENY_EVIDENCE_WRITES = False
        expected = json.loads((ROOT / 'evidence/ghidra/second-area-oracle-episode-1.json').read_text())
        self.assertEqual(scope['result']['sourceSha256'], expected['sourceSha256'])
        self.assertEqual(scope['result']['resultsSha256'], expected['resultsSha256'])
        self.assertEqual(scope['result']['constructorStageSha256'], expected['constructorStageSha256'])

    def test_non_dungeon_spawn_dispatch_is_general(self):
        global DENY_EVIDENCE_WRITES
        DENY_EVIDENCE_WRITES = True
        try:
            with contextlib.redirect_stdout(io.StringIO()):
                scope = runpy.run_path(str(ROOT / 'analysis/check_second_area.py'))
        finally:
            DENY_EVIDENCE_WRITES = False
        data = bytearray(scope['cpu'].mem_read(0xd0000, 65536))
        struct.pack_into('<H', data, 0x3d88 + 2 * 36, 11)
        struct.pack_into('<H', data, 0x4c60, 0)
        struct.pack_into('<I', data, 0x4eb2, 0x12345678)
        records = {str(handle): bytes(scope['cpu'].mem_read(0xd0000 + pointer, size)).hex()
                   for handle, (pointer, size) in scope['heap'].items()}
        state = dict(data=data.hex(), records=records, nextHandle=max(map(int, records)) + 2)
        native, managed = self.compare(dict(state=state, input=dict(elapsed=36000, stop=False)))
        self.assertGreater(len(native['state']['records']), len(records))

    def test_dungeon_setup_runs_without_writing_evidence(self):
        global DENY_EVIDENCE_WRITES
        script = ROOT / 'analysis/check_dungeon_item_population.py'
        scope = {'__file__': str(script), '__name__': 'dungeon_setup'}
        setup = script.read_text().split('memory=bytes', 1)[0]
        DENY_EVIDENCE_WRITES = True
        try:
            with contextlib.redirect_stdout(io.StringIO()):
                exec(compile(setup, str(script), 'exec'), scope)
        finally:
            DENY_EVIDENCE_WRITES = False
        state = scope['snapshot']()
        self.assertEqual(len(bytes.fromhex(state['data'])), 65536)
        self.assertTrue(state['records'])

    def test_parameterized_native_dungeon_constructor_matches_existing_states(self):
        global DENY_EVIDENCE_WRITES
        path = ROOT / 'evidence/ghidra/dungeon-constructor-episode-1.json.gz'
        traces = json.loads(gzip.decompress(path.read_bytes()))['traces']
        for index in (0, 9, 18):
            trace = traces[index]
            data = bytes.fromhex(trace['before']['data'])
            request = dict(operation='construct-dungeon', input=dict(
                seed=trace['seed'], floor=trace['level'], difficulty=struct.unpack_from('<H', data, 0x4c60)[0]))
            with self.subTest(floor=trace['level']):
                DENY_EVIDENCE_WRITES = True
                try:
                    output = step(request)
                finally:
                    DENY_EVIDENCE_WRITES = False
                self.assertEqual(output['provenance'], 'prepared-development-setup')
                self.assertEqual(output['state'], trace['after'])

    def test_prepared_constructor_rejects_reserved_and_invalid_inputs(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-held-out-reservation.json').read_text())
        for inputs in (dict(seed=reservation['seeds'][0], floor=3, difficulty=0),
                       dict(seed=0, floor=3, difficulty=0, attributes=reservation['builds'][0]['attributes']),
                       dict(seed=-1, floor=3, difficulty=0), dict(seed=0, floor=3, difficulty=4)):
            with self.subTest(inputs=inputs), self.assertRaises(ValueError):
                step(dict(operation='construct-dungeon', input=inputs))
        held_out = step(dict(operation='construct-dungeon', input=dict(
            seed=reservation['seeds'][0], floor=3, difficulty=0,
            attributes=reservation['builds'][0]['attributes'], purchases=0,
            purpose='held-out-validation')))
        self.assertEqual(held_out['provenance'], 'reserved-held-out-prepared-setup')
        self.assertTrue(held_out['state']['records'])
        for inputs in (dict(seed=0, floor=3, difficulty=0, attributes=reservation['builds'][0]['attributes'],
                            purpose='held-out-validation'),
                       dict(seed=reservation['seeds'][0], floor=6, difficulty=0,
                            attributes=reservation['builds'][0]['attributes'], purpose='held-out-validation')):
            with self.subTest(held_out_inputs=inputs), self.assertRaises(ValueError):
                step(dict(operation='construct-dungeon', input=inputs))

    def test_generated_development_floors_continue_through_both_drivers(self):
        global DENY_EVIDENCE_WRITES
        deaths = surviving_trajectories = combat_messages = 0
        builds = ([58, 58, 57, 57], [72, 63, 50, 45], [45, 45, 68, 72])
        cases = ((floor, 0x23450000 + floor * 16 + difficulty, difficulty, builds[difficulty % 3])
                 for floor in (3, 4, 5) for difficulty in range(4))
        for floor, seed, difficulty, attributes in cases:
            request = dict(operation='construct-dungeon', input=dict(seed=seed, floor=floor,
                           difficulty=difficulty, attributes=attributes, purchases=0))
            DENY_EVIDENCE_WRITES = True
            try:
                state = step(request)['state']
            finally:
                DENY_EVIDENCE_WRITES = False
            data = bytearray.fromhex(state['data'])
            self.assertEqual(list(data[0x4cec:0x4cf0]), attributes)
            player = struct.unpack_from('<H', data, 0x4dea)[0]
            bag = struct.unpack_from('<H', bytes.fromhex(state['records'][str(player)]), 43 + 13 * 5)[0]
            self.assertEqual(struct.unpack_from('<H', bytes.fromhex(state['records'][str(bag)]), 36)[0], 0)
            data[0x4d1c:0x4d1e] = data[0x3d92 + floor * 36:0x3d94 + floor * 36]
            data[0x4eb6] = 1
            data[0x4c52:0x4c59] = bytes(7)
            for offset in (0x504, 0x506, 0x4154, 0x4de0, 0x4ce6, 0x4e1e):
                struct.pack_into('<H', data, offset, 0)
            state['data'] = data.hex()
            native_state = managed_state = state
            draws = 0
            for action in range(32):
                with self.subTest(floor=floor, action=action):
                    turn = dict(elapsed=25, stop=False)
                    native, managed = self.compare(dict(state=native_state, input=turn),
                                                   dict(state=managed_state, input=turn))
                    draws += len(native['randomDraws'])
                    combat_messages += len(native['messages'])
                    native_state, managed_state = native['state'], managed['state']
                    if bytes.fromhex(native_state['data'])[0x4eb6] == 4:
                        deaths += 1
                        break
            else:
                surviving_trajectories += 1
            self.assertGreater(draws, 0, f'Generated floor {floor}, difficulty {difficulty} did not exercise RNG')
        self.assertGreater(deaths, 0, 'Generated trajectories did not exercise player death')
        self.assertGreater(surviving_trajectories, 0, 'No generated trajectory remained live for 32 turns')
        self.assertGreater(combat_messages, 0, 'Generated trajectories did not exercise combat messages')

    def test_reserved_held_out_turn_trajectories(self):
        global DENY_EVIDENCE_WRITES
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-held-out-reservation.json').read_text())
        passed = turns = draws = deaths = 0
        coverage = set()
        for index, seed in enumerate(reservation['seeds']):
            floor = reservation['floors'][index % len(reservation['floors'])]
            difficulty = reservation['difficulties'][(index // len(reservation['floors'])) % len(reservation['difficulties'])]
            build = reservation['builds'][index // (len(reservation['floors']) * len(reservation['difficulties']))]
            request = dict(operation='construct-dungeon', input=dict(seed=seed, floor=floor,
                difficulty=difficulty, attributes=build['attributes'], purchases=0, purpose='held-out-validation'))
            DENY_EVIDENCE_WRITES = True
            try:
                output = turn_driver.step(request)
            finally:
                DENY_EVIDENCE_WRITES = False
            self.assertEqual(output['provenance'], 'reserved-held-out-prepared-setup')
            state = output['state']
            data = bytearray.fromhex(state['data'])
            self.assertEqual(list(data[0x4cec:0x4cf0]), build['attributes'])
            data[0x4d1c:0x4d1e] = data[0x3d92 + floor * 36:0x3d94 + floor * 36]
            data[0x4eb6] = 1
            data[0x4c52:0x4c59] = bytes(7)
            for offset in (0x504, 0x506, 0x4154, 0x4de0, 0x4ce6, 0x4e1e):
                struct.pack_into('<H', data, offset, 0)
            native_state = dict(state, data=data.hex())
            managed_state = native_state
            trajectory_draws = 0
            for action in range(reservation['turnsPerTrajectory']):
                turn = dict(elapsed=25, stop=False)
                native, managed = self.compare(dict(state=native_state, input=turn),
                                               dict(state=managed_state, input=turn))
                turns += 1
                trajectory_draws += len(native['randomDraws'])
                native_state, managed_state = native['state'], managed['state']
                if bytes.fromhex(native_state['data'])[0x4eb6] == 4:
                    deaths += 1
                    break
            draws += trajectory_draws
            passed += 1
            coverage.add((floor, difficulty, build['name']))
        self.assertEqual(passed, len(reservation['seeds']))
        self.assertEqual(len(coverage), passed, 'Held-out floor/difficulty/build strata were repeated')
        self.assertGreater(draws, 0, 'Held-out trajectories did not exercise RNG')
        self.assertGreater(deaths, 0, 'Held-out trajectories did not exercise death')
        print(f'PASS reserved held-out turns: {passed} seeds, {turns} actions, {len(coverage)} floor/difficulty/build strata, {draws} RNG draws, {deaths} deaths; prepared-start only.')

    def test_invalid_handle_state_is_rejected_by_both_drivers(self):
        for records, next_handle in [({}, 0x10000), ({}, 0x6001), ({'24577': '00'}, 0x6004)]:
            request = dict(operation='random', state=dict(data=bytes(65536).hex(), records=records,
                                                        nextHandle=next_handle), input=dict(bound=1))
            with self.subTest(next_handle=next_handle), self.assertRaises(ValueError):
                step(request)
            self.managed.stdin.write(json.dumps(request) + '\n')
            self.managed.stdin.flush()
            self.assertIn('error', json.loads(self.managed.stdout.readline()))

    def test_queued_turn_preflight_refusal_preserves_state(self):
        state = dict(self.traces[0]['before'])
        data = bytearray.fromhex(state['data'])
        struct.pack_into('<HH', data, 0x32c, 0x39, 25)
        struct.pack_into('<5H', data, 0x4de0, 1, 1, 1, 0, 0)
        state['data'] = data.hex()
        response = self.managed_step(dict(state=state, input=dict(elapsed=25, stop=False)))
        self.assertIn('world-effect callback', response['unsupported'])
        self.assertEqual(response['state'], state)
        self.assertEqual(response['randomDraws'], [])
        self.assertEqual(response['messages'], [])
        self.assertEqual(response['evidenceReads'], [])

    def test_rune_no_cached_dungeon_keeps_same_floor_during_original_turn(self):
        state = dict(self.traces[0]['before'])
        data = bytearray.fromhex(state['data'])
        struct.pack_into('<H', data, 0x96, 0)
        for floor in range(3, 7):
            struct.pack_into('<HH', data, 0x3d8c + floor * 36, 0, 0)
        data[0x4c57], data[0x4c58] = 4, 9
        struct.pack_into('<5H', data, 0x4e1e, 1, 127, 0, 0, 0)
        state['data'] = data.hex()
        native,_=self.compare(dict(state=state,input=dict(elapsed=600,stop=False)))
        self.assertEqual(struct.unpack_from('<H',bytes.fromhex(native['state']['data']),0x96)[0],0)
        self.assertEqual(bytes.fromhex(native['state']['data'])[0x508],0)
        self.assertTrue(native['messages'])

    def test_rune_no_cache_opening_areas_expire_without_reloading_world(self):
        with gzip.open(ROOT/'analysis/recovery/episode-1-global-cache-arena-regression.json.gz','rt') as stream:
            source=json.load(stream)['state']
        source=step(dict(operation='level-enter',state=source,input=dict(level=6,entry=65535)))['state']
        second=step(dict(operation='level-enter',state=source,input=dict(level=2,entry=0)))['state']
        first=step(dict(operation='level-enter',state=second,input=dict(level=1,entry=0)))['state']
        town=step(dict(operation='level-enter',state=first,input=dict(level=0,entry=0)))['state']
        burned_data=bytearray.fromhex(first['data']);burned_data[0x4eb7]|=24
        struct.pack_into('<H',burned_data,0x3d94+36,21)
        burned=step(dict(operation='level-enter',state=dict(first,data=burned_data.hex()),input=dict(level=21,entry=2)))['state']
        for area,state in ((0,town),(1,first),(2,second),(21,burned)):
            with self.subTest(area=area):
                data=bytearray.fromhex(state['data']);data[0x4dee:0x4e1e]=bytes(48)
                memory=dict(state['levelCaches']['memory'])
                for floor in range(3,7):
                    struct.pack_into('<HH',data,0x3d8c+floor*36,0,0);memory.pop(str(floor),None)
                struct.pack_into('<5H',data,0x4e1e,1,127,0,0,0);data[0x508]=1
                state=dict(state,data=data.hex(),levelCaches=dict(state['levelCaches'],memory=memory))
                native,_=self.compare(dict(operation='player-expiry',state=state,input=dict(elapsed=1)),normalize_bitmap_handles=True)
                after=bytes.fromhex(native['state']['data'])
                self.assertEqual(struct.unpack_from('<H',after,0x96)[0],area)
                self.assertEqual(after[0xce2:0x3ce2],data[0xce2:0x3ce2])
                self.assertEqual(after[0x508],0)
                self.assertEqual(native['state']['records'],state['records'])
                self.assertEqual(native['state']['levelCaches'],state['levelCaches'])
                self.assertEqual(native['randomDraws'],[])

    def test_rune_same_floor_gameplay_tail_and_real_merchant_close(self):
        merchant,_=self.junk_sale_state(6,1,True,shop=1)
        ordinary=step(dict(operation='merchant-close',state=merchant,input={}))['state']
        for phase2,animation,input_state in ((False,a,i) for a in (0,1) for i in (0,1,2)):
            with self.subTest(phase2=phase2,animation=animation,input=input_state):
                data=bytearray.fromhex(ordinary['data'])
                for floor in range(3,7):self.assertEqual(struct.unpack_from('<HH',data,0x3d8c+floor*36),(0,0))
                struct.pack_into('<5H',data,0x4e1e,1,127,0,0,0);data[0x508]=1
                struct.pack_into('<H',data,0x330,3);struct.pack_into('<H',data,0x98,input_state)
                struct.pack_into('<H',data,0xb6,animation);data[0x4d1a]|=1
                state=dict(ordinary,data=data.hex())
                native,_=self.compare(dict(operation='player-expiry',state=state,input=dict(elapsed=1)))
                after=bytes.fromhex(native['state']['data'])
                self.assertEqual(struct.unpack_from('<H',after,0x330)[0],0)
                self.assertEqual(struct.unpack_from('<H',after,0x98)[0],0 if input_state==1 else input_state)
                self.assertEqual(after[0x4d1a]&1,0 if animation else 1)
                self.assertEqual(after[0x508],0)
        data=bytearray.fromhex(merchant['data'])
        self.assertEqual(data[0x4eb6],2);self.assertEqual(struct.unpack_from('<H',data,0x4cbc)[0],0)
        struct.pack_into('<5H',data,0x4e1e,1,127,0,0,0);data[0x508]=1
        state=dict(merchant,data=data.hex())
        native,_=self.compare(dict(operation='player-expiry',state=state,input=dict(elapsed=1)))
        after=bytes.fromhex(native['state']['data'])
        self.assertEqual(struct.unpack_from('<H',after,0x96)[0],struct.unpack_from('<H',data,0x96)[0])
        self.assertEqual(after[0x4eb6],1)
        self.assertEqual(struct.unpack_from('<H',after,0x5ae)[0],65535)
        self.assertNotEqual(struct.unpack_from('<H',after,0x32c)[0],0)
        self.assertEqual(after[0x508],0)
        self.assertEqual(native['randomDraws'],[])

    def test_cached_fixed_floor_effect_catch_up_matches_native(self):
        with gzip.open(ROOT / 'analysis/recovery/episode-1-global-cache-arena-regression.json.gz', 'rt') as stream:
            original = json.load(stream)['state']
        for elapsed, kind, parameter, arg0 in ((0, 0, 0, 0), (0, 15, 0, 0), (-600, 15, 0, 0),
                (6000, 0, 0, 0), (600, 15, 0, 0), (600 * 65536, 15, 0, 0),
                (600 * 65537, 15, 0, 0), (6000, 0x64, 20, 8), (6000, 0x7c, 0, 0)):
            with self.subTest(elapsed=elapsed, kind=kind):
                data = bytearray.fromhex(original['data'])
                now = max(struct.unpack_from('<I', data, 0x3cfa)[0], elapsed + 10000)
                struct.pack_into('<I', data, 0x3cfa, now)
                cached = bytearray.fromhex(original['levelCaches']['memory']['9'])
                self.assertEqual(struct.unpack_from('<H', cached, 14)[0], 0)
                struct.pack_into('<I5H', cached, 0, now - elapsed,
                    0 if kind == 0 else 1, kind, parameter, arg0, 0)
                caches = dict(original['levelCaches'], memory=dict(original['levelCaches']['memory']))
                caches['memory']['9'] = cached.hex()
                struct.pack_into('<5H', data, 0x4e1e, 1, 127, 0, 0, 0); data[0x508] = 1
                state = dict(original, data=data.hex(), levelCaches=caches)
                native, managed = self.compare(dict(operation='player-expiry',
                    input=dict(elapsed=10, animationClockCentiseconds=list(range(0, 10000, 100))), state=state),
                    logical_heap_handles=True, allowed_data_differences=range(0x4140, 0x4144))
                after = bytes.fromhex(native['state']['data'])
                self.assertEqual(struct.unpack_from('<H', after, 0x96)[0], 9)
                ticks = max(0, elapsed) // 600 & 0xffff
                self.assertEqual(struct.unpack_from('<H', after, 0x4de0)[0], 1 if kind != 0 and ticks == 0 else 0)
                if kind == 0x7c:
                    registry = struct.unpack_from('<H', after, 0x4eba)[0]
                    self.assertNotEqual(registry, 0)
                    actors = bytes.fromhex(native['state']['records'][str(registry)])
                    self.assertGreater(struct.unpack_from('<H', actors)[0], 0)
                    for index in range(struct.unpack_from('<H', actors)[0]):
                        actor = struct.unpack_from('<H', actors, 4 + index * 2)[0]
                        record = bytes.fromhex(native['state']['records'][str(actor)])
                        self.assertEqual(struct.unpack_from('<I', record, 14)[0], now)

    def test_cached_fixed_floor_pending_effect_expiry_matches_native(self):
        with gzip.open(ROOT / 'analysis/recovery/episode-1-global-cache-arena-regression.json.gz', 'rt') as stream:
            state = json.load(stream)['state']
        data = bytearray.fromhex(state['data']); now = struct.unpack_from('<I', data, 0x3cfa)[0]
        cached = bytearray.fromhex(state['levelCaches']['memory']['9'])
        self.assertEqual(struct.unpack_from('<H', cached, 14)[0], 0)
        struct.pack_into('<I6H', cached, 0, now - 6000, 1, 15, 0, 0, 0, 1)
        cached[16:16] = struct.pack('<7H', 1, 1, 5, 0x64, 20, 8, 0)
        caches = dict(state['levelCaches'], memory=dict(state['levelCaches']['memory']))
        caches['memory']['9'] = cached.hex()
        struct.pack_into('<5H', data, 0x4e1e, 1, 127, 0, 0, 0); data[0x508] = 1
        state = dict(state, data=data.hex(), levelCaches=caches)
        native, managed = self.compare(dict(operation='player-expiry', state=state,
            input=dict(elapsed=10, animationClockCentiseconds=list(range(0, 10000, 100)))),
            logical_heap_handles=True, allowed_data_differences=range(0x4140, 0x4144))
        self.assertEqual(struct.unpack_from('<H', bytes.fromhex(native['state']['data']), 0x4154)[0], 0)

    def test_cached_entry_spell_choice_retains_expired_current_and_pending_until_return(self):
        with gzip.open(ROOT/'analysis/recovery/episode-1-global-cache-arena-regression.json.gz','rt') as stream:
            original=json.load(stream)['state']
        for destination in (9,10):
            for initial_type in (0x67,0,100):
                with self.subTest(destination=destination,initial_type=initial_type):
                    source=(step(dict(operation='level-enter',state=original,input=dict(level=10,entry=65535)))['state']
                        if destination==9 else original)
                    data=bytearray.fromhex(source['data']);now=struct.unpack_from('<I',data,0x3cfa)[0]
                    struct.pack_into('<HII',data,0x4d04,1,0,0)
                    if initial_type==100:
                        struct.pack_into('<H',data,0xb6,0)  # Native animation option OFF, no manufactured clock input.
                        struct.pack_into('<H',data,0x4cfc,1)
                    cached=bytearray.fromhex(source['levelCaches']['memory'][str(destination)])
                    self.assertEqual(struct.unpack_from('<H',cached,14)[0],0)
                    # The second shape first completes a no-op, pops its zero-delay
                    # progression successor, then blocks inside that successor.
                    pending=[(0,0,0,0,0)] if initial_type==0x67 else [(0,0x67,0,0,0),(0,0,0,0,0)]
                    struct.pack_into('<I6H',cached,0,now-6000,1,initial_type,20 if initial_type==100 else 0,8 if initial_type==100 else 0,0,1)
                    queue=struct.pack('<2H',len(pending),len(pending))+b''.join(struct.pack('<5H',*row) for row in pending)
                    cached[16:16]=queue
                    caches=dict(source['levelCaches'],memory=dict(source['levelCaches']['memory']))
                    caches['memory'][str(destination)]=cached.hex()
                    state=dict(source,data=data.hex(),levelCaches=caches)
                    request=dict(operation='level-enter',state=state,input=dict(level=destination,entry=2 if destination==9 else 65535))
                    native=step(request);after=bytes.fromhex(native['state']['data'])
                    self.assertTrue(native['nativeEntrySuspended'])
                    self.assertFalse(native['entryContract']['wholeCallerCompleted'])
                    self.assertEqual(native['pendingSpellChoice'],dict(level=2,choices=[0,1,2,3,4]))
                    self.assertEqual(struct.unpack_from('<5H',after,0x4de0),(0,0x67,0,0,0))
                    pointer=struct.unpack_from('<H',after,0x4154)[0]
                    pending_raw=bytes.fromhex(native['state']['records'][str(pointer)])
                    self.assertEqual(struct.unpack_from('<H',pending_raw)[0],1)
                    self.assertEqual(struct.unpack_from('<5H',pending_raw,4),(0,0,0,0,0))
                    self.assertEqual(struct.unpack_from('<H',after,0x484)[0],1)
                    self.assertTrue(after[0x4eb7]&0x80)
                    # Compare complete native ownership/heap/RNG at the modal boundary,
                    # then rerun the SAME before-state with its actual eligible choice.
                    _,managed=self.compare(request,logical_heap_handles=True,
                        allowed_data_differences=range(0x4140,0x4144))  # Existing entry GDI latches only.
                    self.assertEqual(managed['pendingSpellChoice'],native['pendingSpellChoice'])
                    completed,_=self.compare(dict(request,input=dict(request['input'],spellChoices=[0])),
                        logical_heap_handles=True,allowed_data_differences=range(0x4140,0x4144))
                    self.assertFalse(completed['nativeEntrySuspended'])
                    final=bytes.fromhex(completed['state']['data'])
                    self.assertEqual(struct.unpack_from('<H',final,0x4154)[0],0)
                    self.assertEqual(struct.unpack_from('<H',final,0x484)[0],0)
                    self.assertFalse(final[0x4eb7]&0x80)

    def test_queued_stair_cached_spell_choice_completes_outer_cost_once(self):
        with gzip.open(ROOT/'analysis/recovery/episode-1-global-cache-arena-regression.json.gz','rt') as stream:
            source=json.load(stream)['state']
        source=step(dict(operation='level-enter',state=source,input=dict(level=10,entry=65535)))['state']
        source=step(dict(operation='level-enter',state=source,input=dict(level=9,entry=2)))['state']
        data=bytearray.fromhex(source['data']);now=struct.unpack_from('<I',data,0x3cfa)[0]
        struct.pack_into('<HII',data,0x4d04,1,0,0)
        cached=bytearray.fromhex(source['levelCaches']['memory']['10'])
        self.assertEqual(struct.unpack_from('<H',cached,14)[0],0)
        struct.pack_into('<I6H',cached,0,now-6000,1,0x67,0,0,0,1)
        cached[16:16]=struct.pack('<7H',1,1,0,0,0,0,0)
        caches=dict(source['levelCaches'],memory=dict(source['levelCaches']['memory']))
        caches['memory']['10']=cached.hex()
        request=dict(operation='queued-movement',state=dict(source,data=data.hex(),levelCaches=caches),
            input=dict(action=10,spellChoices=[0]))
        native,managed=self.compare(request,logical_heap_handles=True,
            allowed_data_differences=range(0x4140,0x4144))  # Existing entry GDI latches only.
        after=bytes.fromhex(native['state']['data'])
        self.assertEqual(struct.unpack_from('<H',after,0x96)[0],10)
        self.assertEqual(native['nativeSpellChoices'],[0])
        self.assertEqual(struct.unpack_from('<H',after,0x4154)[0],0)
        percent=max(1,50*struct.unpack_from('<H',data,0x4d18)[0]//100)&0xffff
        cost=max(1,percent*struct.unpack_from('<H',data,0x4d16)[0]//struct.unpack_from('<H',data,0x4d14)[0])&0xffff
        self.assertEqual(struct.unpack_from('<I',after,0x3cfa)[0],now+cost)
        self.assertIsNone(managed['pendingSpellChoice'])

    def test_cached_fixed_floor_interactive_catch_up_refuses_atomically(self):
        with gzip.open(ROOT / 'analysis/recovery/episode-1-global-cache-arena-regression.json.gz', 'rt') as stream:
            state = json.load(stream)['state']
        data = bytearray.fromhex(state['data']); now = struct.unpack_from('<I', data, 0x3cfa)[0]
        struct.pack_into('<H', data, 0x4d04, 1); struct.pack_into('<II', data, 0x4d06, 0, 0)
        cached = bytearray.fromhex(state['levelCaches']['memory']['9'])
        struct.pack_into('<I5H', cached, 0, now - 6000, 1, 0x67, 0, 0, 0)
        caches = dict(state['levelCaches'], memory=dict(state['levelCaches']['memory']))
        caches['memory']['9'] = cached.hex()
        struct.pack_into('<5H', data, 0x4e1e, 1, 127, 0, 0, 0); data[0x508] = 1
        state = dict(state, data=data.hex(), levelCaches=caches)
        response = self.managed_step(dict(operation='player-expiry', input=dict(elapsed=10), state=state))
        self.assertIn('Native1050:0714', response['unsupported'])
        self.assertIn('outer callback continuation', response['unsupported'])
        self.assertEqual(response['state'], state)
        self.assertEqual(response['randomDraws'], [])

    def test_zero_timestamp_cache_fallback_preserves_native_world_heap_ownership(self):
        with gzip.open(ROOT/'analysis/recovery/episode-1-global-cache-arena-regression.json.gz','rt') as stream:
            original=json.load(stream)['state']
        level=14;clock='1993-08-07T14:22:09+00:00';controls={}
        for scenario in ('positive-memory','zero-memory-constructor','zero-disk-constructor','both-zero-constructor','zero-memory-positive-disk'):
            for queued in (False,True):
                for entry in (0,65535):
                    with self.subTest(scenario=scenario,queued=queued,entry=entry):
                        data=bytearray.fromhex(original['data']);now=struct.unpack_from('<I',data,0x3cfa)[0]
                        base=bytes.fromhex(original['levelCaches']['memory'][str(level)])
                        def payload(timestamp,parameter,delay):
                            raw=bytearray(base)
                            struct.pack_into('<I6H',raw,0,timestamp,3,0x40,parameter,0,0,int(queued))
                            if queued:raw[16:16]=struct.pack('<7H',1,1,delay,0,parameter,2,3)
                            return raw.hex()
                        memory=payload(now if scenario=='positive-memory' else 0,7,4)
                        disk=payload(now if scenario=='zero-memory-positive-disk' else 0,9,6)
                        caches=dict(original['levelCaches'],memory=dict(original['levelCaches']['memory']),disk={})
                        if scenario=='zero-disk-constructor':
                            caches['memory'].pop(str(level));struct.pack_into('<H',data,0x3d8c+level*36,0)
                        else:caches['memory'][str(level)]=memory
                        if scenario in ('zero-disk-constructor','both-zero-constructor','zero-memory-positive-disk'):
                            struct.pack_into('<H',data,0x3d8e+level*36,1)
                            caches.update(disk={'1':disk},nextDiskCacheToken=2)
                        state=dict(original,data=data.hex(),levelCaches=caches)
                        request=dict(operation='level-enter',state=state,input=dict(level=level,entry=entry,localDateTime=clock))
                        native=step(request);after=bytes.fromhex(native['state']['data'])
                        self.assertEqual(struct.unpack_from('<I',after,0x3cfa)[0],now)
                        self.assertEqual(struct.unpack_from('<2H',after,0x3d8c+level*36),(0,0))
                        self.assertNotIn(str(level),native['state']['levelCaches']['memory'])
                        self.assertEqual(native['state']['levelCaches']['disk'],{})
                        registry=struct.unpack_from('<H',after,0x4eba)[0]
                        rr=bytes.fromhex(native['state']['records'][str(registry)])
                        table=struct.unpack_from('<256H',after,0x4960)
                        if scenario=='positive-memory':controls[queued,entry]=native
                        else:
                            control=controls[queued,entry];before_after=bytes.fromhex(control['state']['data'])
                            self.assertEqual(registry,struct.unpack_from('<H',before_after,0x4eba)[0])
                            self.assertTrue(set(control['state']['records']).issubset(native['state']['records']))
                            if scenario in ('zero-memory-constructor','zero-disk-constructor'):
                                old_table=struct.unpack_from('<256H',before_after,0x4960)
                                for index,handle in enumerate(old_table):
                                    if handle:self.assertEqual(table[index],handle)
                                self.assertGreater(struct.unpack_from('<H',rr)[0],7)
                                self.assertGreater(len(native['randomDraws']),len(control['randomDraws']))
                                for cell in range(64*64):
                                    index=before_after[0xce2+cell*3+2]
                                    if index:self.assertEqual(after[0xce2+cell*3+2],index)
                        expected_count=7 if scenario=='positive-memory' else 14 if scenario=='zero-memory-positive-disk' else None
                        if expected_count is not None:self.assertEqual(struct.unpack_from('<H',rr)[0],expected_count)
                        if scenario=='zero-memory-positive-disk':
                            # Both complete restores allocate. The second restore APPENDS
                            # to the SAME registry; first actors stay registered but unmapped.
                            actors=struct.unpack_from('<14H',rr,4)
                            table=struct.unpack_from('<256H',after,0x4960)
                            mapped={struct.unpack_from('<H',bytes.fromhex(native['state']['records'][str(h)]))[0] for h in table if h}
                            self.assertTrue(set(actors[:7]).isdisjoint(mapped))
                            self.assertTrue(set(actors[7:]).issubset(mapped))
                        if queued:
                            pointer=struct.unpack_from('<H',after,0x4154)[0]
                            active=bytes.fromhex(native['state']['records'][str(pointer)])
                            expected_parameter=8 if scenario in ('zero-disk-constructor','both-zero-constructor','zero-memory-positive-disk') else 6
                            self.assertEqual(struct.unpack_from('<5H',active,4),(6 if expected_parameter==8 else 4,0,expected_parameter,2,3))
                        # Existing disk CRT bookkeeping and entry GDI latches only;
                        # all restored/orphaned records, registry and queue remain strict.
                        allowed=(*range(0x4140,0x4144),)
                        if caches['disk']:allowed=(0x08fe,0x0a4e,0x0a4f,*allowed)
                        self.compare(request,logical_heap_handles=True,allowed_data_differences=allowed)

    def test_zero_timestamp_fixed_cache_construction_retains_restored_world(self):
        with gzip.open(ROOT/'analysis/recovery/episode-1-global-cache-arena-regression.json.gz','rt') as stream:
            original=json.load(stream)['state']
        town=original
        for destination,entry in ((6,65535),(2,0),(1,0)):
            town=step(dict(operation='level-enter',state=town,input=dict(level=destination,entry=entry)))['state']
        town_data=bytearray.fromhex(town['data']);town_data[0x4eb7]|=16
        town=dict(town,data=town_data.hex())
        road=step(dict(operation='level-enter',state=town,input=dict(level=7,entry=0)))['state']
        lower_road=step(dict(operation='level-enter',state=road,input=dict(level=8,entry=0)))['state']
        for level in (7,8,9,21):
            source={7:town,8:road,9:lower_road,21:town}[level]
            entry=2 if level==21 else 0
            for queued in (False,True):
                control=None
                for scenario in ('positive-memory','zero-memory-constructor','zero-disk-constructor',
                                 'both-zero-constructor','zero-memory-positive-disk'):
                    with self.subTest(level=level,queued=queued,scenario=scenario):
                        data=bytearray.fromhex(source['data'])
                        # Native preparation has process-local LOADBITMAP handles.
                        # Start both headless processes without inherited GDI objects.
                        data[0x4dee:0x4e1e]=bytes(48)
                        if level==21:
                            data[0x4eb7]|=24
                            struct.pack_into('<H',data,0x3d94+36,21)
                        now=struct.unpack_from('<I',data,0x3cfa)[0]
                        base=bytes.fromhex(original['levelCaches']['memory'][str(level)])
                        self.assertEqual(struct.unpack_from('<H',base,14)[0],0)
                        def payload(timestamp,parameter):
                            raw=bytearray(base)
                            struct.pack_into('<I6H',raw,0,timestamp,3,64,parameter,0,0,int(queued))
                            if queued: raw[16:16]=struct.pack('<7H',1,1,6,0,parameter,2,3)
                            return raw.hex()
                        caches=dict(source['levelCaches'],memory=dict(source['levelCaches']['memory']),disk={})
                        caches['memory'][str(level)]=payload(now if scenario=='positive-memory' else 0,7)
                        if scenario=='zero-disk-constructor':
                            caches['memory'].pop(str(level))
                            struct.pack_into('<H',data,0x3d8c+level*36,0)
                        if scenario in ('zero-disk-constructor','both-zero-constructor','zero-memory-positive-disk'):
                            struct.pack_into('<H',data,0x3d8e+level*36,1)
                            caches.update(disk={'1':payload(now if scenario=='zero-memory-positive-disk' else 0,9)},
                                          nextDiskCacheToken=2)
                        request=dict(operation='level-enter',state=dict(source,data=data.hex(),levelCaches=caches),
                            input=dict(level=level,entry=entry,localDateTime='1993-08-07T14:22:09+00:00'))
                        native=step(request);after=bytes.fromhex(native['state']['data'])
                        self.assertEqual(struct.unpack_from('<I',after,0x3cfa)[0],now)
                        self.assertEqual(struct.unpack_from('<2H',after,0x3d8c+level*36),(0,0))
                        self.assertNotIn(str(level),native['state']['levelCaches']['memory'])
                        self.assertEqual(native['state']['levelCaches']['disk'],{})
                        if scenario=='positive-memory': control=native
                        elif scenario in ('zero-memory-constructor','zero-disk-constructor'):
                            previous=bytes.fromhex(control['state']['data'])
                            # Construction overlays terrain/descriptors but does not
                            # release the restored table, registry, or object records.
                            for index,handle in enumerate(struct.unpack_from('<256H',previous,0x4960)):
                                if handle: self.assertEqual(struct.unpack_from('<H',after,0x4960+index*2)[0],handle)
                            self.assertTrue(set(control['state']['records']).issubset(native['state']['records']))
                            self.assertEqual(after[0x4eba:0x4ebc],previous[0x4eba:0x4ebc])
                        if queued:
                            pointer=struct.unpack_from('<H',after,0x4154)[0]
                            pending=bytes.fromhex(native['state']['records'][str(pointer)])
                            parameter=8 if caches['disk'] else 6
                            self.assertEqual(struct.unpack_from('<5H',pending,4),(6,0,parameter,2,3))
                        # Preserve the established entry GDI/CRT boundary; no new
                        # exclusions for map, table, registry, queues or heap.
                        allowed=tuple(range(0x4140,0x4144))
                        if caches['disk']: allowed=(0x08fe,0x0a4e,0x0a4f,*allowed)
                        self.compare(request,logical_heap_handles=True,allowed_data_differences=allowed,
                            normalize_bitmap_handles=True)

    def test_zero_timestamp_opening_fixed_cache_construction_retains_restored_world(self):
        with gzip.open(ROOT/'analysis/recovery/episode-1-global-cache-arena-regression.json.gz','rt') as stream:
            original=json.load(stream)['state']
        dungeon=step(dict(operation='level-enter',state=original,input=dict(level=6,entry=65535)))['state']
        second=step(dict(operation='level-enter',state=dungeon,input=dict(level=2,entry=0)))['state']
        first=step(dict(operation='level-enter',state=second,input=dict(level=1,entry=0)))['state']
        for level in (0,1,2):
            source=first if level in (0,2) else second
            entry=0
            for queued in (False,True):
                control=None
                for scenario in ('positive-memory','zero-memory-constructor','zero-disk-constructor',
                                 'both-zero-constructor','zero-memory-positive-disk'):
                    with self.subTest(level=level,queued=queued,scenario=scenario):
                        data=bytearray.fromhex(source['data'])
                        # Native preparation has process-local LOADBITMAP handles.
                        # Start both headless processes without inherited GDI objects.
                        data[0x4dee:0x4e1e]=bytes(48)
                        now=struct.unpack_from('<I',data,0x3cfa)[0]
                        base=bytes.fromhex(original['levelCaches']['memory'][str(level)])
                        self.assertEqual(struct.unpack_from('<H',base,14)[0],0)
                        def payload(timestamp,parameter):
                            raw=bytearray(base)
                            struct.pack_into('<I6H',raw,0,timestamp,3,64,parameter,0,0,int(queued))
                            if queued: raw[16:16]=struct.pack('<7H',1,1,6,0,parameter,2,3)
                            return raw.hex()
                        caches=dict(source['levelCaches'],memory=dict(source['levelCaches']['memory']),disk={})
                        caches['memory'][str(level)]=payload(now if scenario=='positive-memory' else 0,7)
                        if scenario=='zero-disk-constructor':
                            caches['memory'].pop(str(level))
                            struct.pack_into('<H',data,0x3d8c+level*36,0)
                        if scenario in ('zero-disk-constructor','both-zero-constructor','zero-memory-positive-disk'):
                            struct.pack_into('<H',data,0x3d8e+level*36,1)
                            caches.update(disk={'1':payload(now if scenario=='zero-memory-positive-disk' else 0,9)},
                                          nextDiskCacheToken=2)
                        request=dict(operation='level-enter',state=dict(source,data=data.hex(),levelCaches=caches),
                            input=dict(level=level,entry=entry,localDateTime='1993-08-07T14:22:09+00:00'))
                        native=step(request);after=bytes.fromhex(native['state']['data'])
                        self.assertEqual(struct.unpack_from('<I',after,0x3cfa)[0],now)
                        self.assertEqual(struct.unpack_from('<2H',after,0x3d8c+level*36),(0,0))
                        self.assertNotIn(str(level),native['state']['levelCaches']['memory'])
                        self.assertEqual(native['state']['levelCaches']['disk'],{})
                        if scenario=='positive-memory': control=native
                        elif scenario in ('zero-memory-constructor','zero-disk-constructor'):
                            previous=bytes.fromhex(control['state']['data'])
                            # Construction overlays terrain/descriptors but does not
                            # release the restored table, registry, or object records.
                            for index,handle in enumerate(struct.unpack_from('<256H',previous,0x4960)):
                                if handle: self.assertEqual(struct.unpack_from('<H',after,0x4960+index*2)[0],handle)
                            self.assertTrue(set(control['state']['records']).issubset(native['state']['records']))
                            self.assertEqual(after[0x4eba:0x4ebc],previous[0x4eba:0x4ebc])
                            if level==2:
                                # 10d8:0025 writes terrain only; unlike the towns,
                                # it does not reset inherited flags to six.
                                inherited=[cell for cell in range(0xa00)
                                    if previous[0xce3+cell*3] and
                                    previous[0xce4+cell*3]==after[0xce4+cell*3]]
                                self.assertTrue(inherited)
                                for cell in inherited:
                                    flag=0xce3+cell*3
                                    self.assertEqual(after[flag]&previous[flag],previous[flag])
                        if queued:
                            pointer=struct.unpack_from('<H',after,0x4154)[0]
                            pending=bytes.fromhex(native['state']['records'][str(pointer)])
                            parameter=8 if caches['disk'] else 6
                            self.assertEqual(struct.unpack_from('<5H',pending,4),(6,0,parameter,2,3))
                        # Preserve the established entry GDI/CRT boundary; no new
                        # exclusions for map, table, registry, queues or heap.
                        allowed=tuple(range(0x4140,0x4144))
                        if caches['disk']: allowed=(0x08fe,0x0a4e,0x0a4f,*allowed)
                        self.compare(request,logical_heap_handles=True,allowed_data_differences=allowed,
                            normalize_bitmap_handles=True)

    def test_zero_timestamp_memory_with_unresolved_disk_descriptor_refuses_atomically(self):
        with gzip.open(ROOT/'analysis/recovery/episode-1-global-cache-arena-regression.json.gz','rt') as stream:
            original=json.load(stream)['state']
        data=bytearray.fromhex(original['data']);level=14
        struct.pack_into('<H',data,0x3d8e+level*36,1)
        cached=bytearray.fromhex(original['levelCaches']['memory'][str(level)])
        struct.pack_into('<I',cached,0,0)
        caches=dict(original['levelCaches'],memory=dict(original['levelCaches']['memory']),disk={})
        caches['memory'][str(level)]=cached.hex()
        state=dict(original,data=data.hex(),levelCaches=caches)
        request=dict(operation='level-enter',state=state,input=dict(level=level,entry=0,localDateTime='1993-08-07T14:22:09+00:00'))
        managed=self.managed_step(request)
        self.assertIn('described level-cache payload',managed['unsupported'])
        self.assertEqual(managed['state'],state)
        self.assertEqual(managed['messages'],[])
        self.assertEqual(managed['randomDraws'],[])
        self.assertEqual(managed['evidenceReads'],[])

    def test_zero_timestamp_loaded_cache_rune_continues_native_0494_0694(self):
        with gzip.open(ROOT / 'analysis/recovery/episode-1-global-cache-arena-regression.json.gz', 'rt') as stream:
            state = json.load(stream)['state']
        data = bytearray.fromhex(state['data'])
        cached = bytearray.fromhex(state['levelCaches']['memory']['9'])
        struct.pack_into('<I', cached, 0, 0)
        caches = dict(state['levelCaches'], memory=dict(state['levelCaches']['memory']))
        caches['memory']['9'] = cached.hex()
        struct.pack_into('<5H', data, 0x4e1e, 1, 127, 0, 0, 0); data[0x508] = 1
        state = dict(state, data=data.hex(), levelCaches=caches)
        request = dict(operation='player-expiry', input=dict(elapsed=10), state=state)
        native = step(request)
        self.assertEqual(struct.unpack_from('<H', bytes.fromhex(native['state']['data']), 0x96)[0], 9)
        self.assertGreater(len(native['randomDraws']), 0)
        self.compare(request,logical_heap_handles=True,
            allowed_data_differences=range(0x4140,0x4144),normalize_bitmap_handles=True)

    def test_cached_second_area_entry_preserves_native_inherited_view(self):
        with gzip.open(ROOT / 'analysis/recovery/episode-1-global-cache-arena-regression.json.gz', 'rt') as stream:
            state = json.load(stream)['state']
        for destination, entry in ((6, 65535), (2, 0)):
            native, managed = self.compare(dict(operation='level-enter', input=dict(level=destination, entry=entry), state=state),
                logical_heap_handles=True, allowed_data_differences=range(0x4140, 0x4144))
            state = native['state']

    def test_cached_smaller_map_entry_recenters_and_adjusts_native_region(self):
        with gzip.open(ROOT / 'analysis/recovery/episode-1-global-cache-arena-regression.json.gz', 'rt') as stream:
            original = json.load(stream)['state']
        native, _ = self.compare(dict(operation='level-enter', input=dict(level=6, entry=65535), state=original),
            logical_heap_handles=True, allowed_data_differences=range(0x4140, 0x4144))
        original = native['state']
        for entry, region in ((0, False), (2, False), (0, True), (2, True)):
            with self.subTest(entry=entry, region=region):
                state = dict(original)
                if region:
                    data = bytearray.fromhex(state['data']); struct.pack_into('<H', data, 0xb4, 1)
                    cached = bytes.fromhex(state['levelCaches']['memory']['2'])
                    self.assertEqual(struct.unpack_from('<H', cached, 14)[0], 0)
                    cursor = 16; planes = []
                    for plane in range(3):
                        cells = bytearray()
                        while len(cells) < 4096:
                            count, value = cached[cursor:cursor + 2]; cursor += 2
                            cells.extend(bytes((value,)) * count)
                        self.assertEqual(len(cells), 4096); planes.append(cells)
                    for y in range(30, 40):
                        for x in range(20, 48): planes[1][y * 64 + x] |= 0x20
                    encoded = bytearray(cached[:16])
                    for cells in planes:
                        start = 0
                        while start < len(cells):
                            end = start + 1
                            while end < len(cells) and end - start < 255 and cells[end] == cells[start]: end += 1
                            encoded.extend((end - start, cells[start])); start = end
                    encoded.extend(cached[cursor:])
                    caches = dict(state['levelCaches'], memory=dict(state['levelCaches']['memory']))
                    caches['memory']['2'] = encoded.hex(); state = dict(state, data=data.hex(), levelCaches=caches)
                native, _ = self.compare(dict(operation='level-enter', input=dict(level=2, entry=entry), state=state),
                    logical_heap_handles=True, allowed_data_differences=range(0x4140, 0x4144))
                after = bytes.fromhex(native['state']['data'])
                if entry == 2:
                    self.assertEqual(struct.unpack_from('<H', after, 0x3d84)[0], 21)
                    self.assertEqual(struct.unpack_from('<H', after, 0x4be8)[0], 3)

    def test_teleport_positioning_after_cached_smaller_map_entry_matches_native(self):
        with gzip.open(ROOT / 'analysis/recovery/episode-1-global-cache-arena-regression.json.gz', 'rt') as stream:
            state = json.load(stream)['state']
        for destination, entry in ((6, 65535), (2, 0)):
            native, _ = self.compare(dict(operation='level-enter', input=dict(level=destination, entry=entry), state=state),
                logical_heap_handles=True, allowed_data_differences=range(0x4140, 0x4144))
            state = native['state']
        for index in (4, 25):
            for span, animation in ((None, 0), (None, 1), (64, 0), (64, 1)):
                with self.subTest(index=index, span=span, animation=animation):
                    data = bytearray.fromhex(state['data']); data[0x63e + index * 12] = 3
                    struct.pack_into('<4H', data, 0x4cfc, 1000, 1000, 100, 100)
                    struct.pack_into('<H', data, 0xb6, animation)
                    if span:
                        for offset, value in ((0x495e, span), (0x4d68, span), (0x3d84, 0),
                                (0x4be8, 0), (0x4dde, span), (0x3cf6, span)):
                            struct.pack_into('<H', data, offset, value)
                    self.compare(dict(operation='spell-immediate', state=dict(state, data=data.hex()),
                        input=dict(index=index, animationClockCentiseconds=list(range(0, 10000, 100)))),
                        logical_heap_handles=True, allowed_data_differences=range(0x4140, 0x4144))

    def test_type_four_town_stock_ownership_departure_and_cached_return(self):
        # Compose a native town and original merchant-generated stock, not an earned
        # campaign save. Preparation is not an assertion about town construction.
        with gzip.open(ROOT / 'analysis/recovery/episode-1-global-cache-arena-regression.json.gz', 'rt') as stream:
            state = json.load(stream)['state']
        for level, entry in ((6,65535),(2,0),(1,0)):
            state = step(dict(operation='level-enter',state=state,input=dict(level=level,entry=entry)))['state']
        data=bytearray.fromhex(state['data']);data[0x4eb7]|=16
        state=step(dict(operation='level-enter',state=dict(state,data=data.hex()),input=dict(level=7,entry=0)))['state']
        # Headless input has no process bitmap handles.20f2 clears exactly[4dee,4e1e).
        data=bytearray.fromhex(state['data']);data[0x4dee:0x4e1e]=bytes(48)
        state=dict(state,data=data.hex())
        for descriptor in range(4,8):
            data=bytearray.fromhex(state['data']);y,x=data[0x522+descriptor*14:0x524+descriptor*14]
            data[0x4d1c:0x4d20]=bytes((y,x-1,y,x-1))
            origin=0xce2+(y*64+x-1)*3
            data[origin:origin+3]=bytes((1,0,0));data[origin+3:origin+5]=bytes((1,1))
            data[0x4eb6]=1
            for offset,value in ((0x508,0),(0x5ae,65535),(0x4d88,1),(0x4d8a,0),(0x4cbc,0)):
                struct.pack_into('<H',data,offset,value)
            native,_=self.compare(dict(operation='queued-movement',state=dict(state,data=data.hex()),input=dict(action=3)),split_multiline_messages=True)
            self.assertEqual(bytes.fromhex(native['state']['data'])[0x4eb6],2)
            native,_=self.compare(dict(operation='merchant-close',state=native['state'],input={}),split_multiline_messages=True)
            state=native['state']
        before=bytes.fromhex(state['data'])
        stocks=[struct.unpack_from('<H',before,0x52e+shop*14)[0] for shop in range(4,8)]
        self.assertTrue(all(stocks))
        counts=[struct.unpack_from('<H',bytes.fromhex(state['records'][str(handle)]),36)[0] for handle in stocks]
        for level,entry in ((8,0),(7,2)):
            native,managed=self.compare(dict(operation='level-enter',state=state,input=dict(level=level,entry=entry)),
                logical_heap_handles=True,normalize_bitmap_handles=True)
            state=native['state'];after=bytes.fromhex(state['data'])
            values=[struct.unpack_from('<H',after,0x52e+shop*14)[0] for shop in range(4,8)]
            if level==8:
                self.assertEqual(values,[0]*4)
                self.assertIn('7',managed['state']['levelCaches']['memory'])
            else:
                self.assertTrue(all(values))
                self.assertEqual([struct.unpack_from('<H',bytes.fromhex(state['records'][str(handle)]),36)[0] for handle in values],counts)
                for shop in range(4,8):
                    y,x=after[0x522+shop*14:0x524+shop*14]
                    index=after[0xce2+(y*64+x)*3+2]
                    handle=struct.unpack_from('<H',after,0x4960+index*2)[0]
                    self.assertEqual(bytes.fromhex(state['records'][str(handle)])[2:4],bytes(2))

    def test_cached_town_effect_catch_up_matches_native(self):
        with gzip.open(ROOT / 'analysis/recovery/episode-1-global-cache-arena-regression.json.gz', 'rt') as stream:
            state = json.load(stream)['state']
        for destination, entry in ((6, 65535), (2, 0)):
            native, _ = self.compare(dict(operation='level-enter', input=dict(level=destination, entry=entry), state=state),
                logical_heap_handles=True, allowed_data_differences=range(0x4140, 0x4144))
            state = native['state']
        for elapsed, kind in ((0, 0), (-600, 15), (6000, 0x64)):
            with self.subTest(elapsed=elapsed, kind=kind):
                data = bytearray.fromhex(state['data']); now = struct.unpack_from('<I', data, 0x3cfa)[0]
                cached = bytearray.fromhex(state['levelCaches']['memory']['1'])
                self.assertEqual(struct.unpack_from('<H', cached, 14)[0], 0)
                struct.pack_into('<I5H', cached, 0, now - elapsed, 1 if kind else 0, kind, 20 if kind == 0x64 else 0, 8, 0)
                caches = dict(state['levelCaches'], memory=dict(state['levelCaches']['memory']))
                caches['memory']['1'] = cached.hex()
                # 10a0:212a stores LOADBITMAP identities at these two words; 20f2 only deletes/zeros them.
                # Original graphics/resource selection and all gameplay bytes remain compared.
                native, managed = self.compare(dict(operation='level-enter', state=dict(state, levelCaches=caches),
                    input=dict(level=1, entry=0, animationClockCentiseconds=list(range(0, 10000, 100)))),
                    logical_heap_handles=True,
                    allowed_data_differences=(*range(0x4140, 0x4144), 0x4df4, 0x4df5, 0x4dfc, 0x4dfd))
                after = bytes.fromhex(native['state']['data'])
                self.assertEqual(struct.unpack_from('<H', after, 0x96)[0], 1)
                self.assertEqual(struct.unpack_from('<H', after, 0x4de0)[0], 1 if elapsed < 0 else 0)

    def test_level_entry_releases_every_native_creature_template_without_dispatch(self):
        with gzip.open(ROOT / 'evidence/ghidra/cold-ball-effect-episode-1.json.gz', 'rt') as stream:
            cases = {case['species']: case for case in json.load(stream)['primaryTraces']}
        self.assertEqual(len(cases), 51)
        for species, trace in cases.items():
            with self.subTest(species=species):
                state = dict(trace['before'], records=dict(trace['before']['records']))
                state['nextHandle'] = max(map(int, state['records'])) + 2
                # No actor turn runs: native0494 stores then frees the entire source floor.
                self.compare(dict(operation='level-enter', state=state,
                    input=dict(level=4, entry=65535, localDateTime='1993-08-07T14:22:09+00:00')),
                    logical_heap_handles=True, allowed_data_differences=range(0x4140, 0x4144))

    def test_level_entry_preserves_unpositioned_registered_native_orphan(self):
        with gzip.open(ROOT / 'evidence/ghidra/cold-ball-effect-episode-1.json.gz', 'rt') as stream:
            trace = json.load(stream)['primaryTraces'][0]
        state = dict(trace['before'], records=dict(trace['before']['records']))
        state['nextHandle'] = max(map(int, state['records'])) + 2
        data = bytearray.fromhex(state['data']); actor_handle = trace['actor']
        actor = bytearray.fromhex(state['records'][str(actor_handle)]); actor[22] = 255
        state['records'][str(actor_handle)] = actor.hex()
        for index in range(1, 256):
            handle = struct.unpack_from('<H', data, 0x4960 + index * 2)[0]
            if handle and struct.unpack_from('<H', bytes.fromhex(state['records'][str(handle)]))[0] == actor_handle:
                obj = bytearray.fromhex(state['records'][str(handle)]); struct.pack_into('<H', obj, 0, 0)
                state['records'][str(handle)] = obj.hex(); break
        else: self.fail('Native source actor was not positioned before the orphan transform')
        state['data'] = data.hex()
        for no_attacks in (False, True):
            with self.subTest(no_attacks=no_attacks):
                orphan = actor[:34] if no_attacks else actor
                if no_attacks: orphan[18] = 0
                candidate = dict(state, records=dict(state['records']))
                candidate['records'][str(actor_handle)] = orphan.hex()
                native, _ = self.compare(dict(operation='level-enter', state=candidate,
                    input=dict(level=4, entry=65535, localDateTime='1993-08-07T14:22:09+00:00')),
                    logical_heap_handles=True, allowed_data_differences=range(0x4140, 0x4144))
                self.assertEqual(native['state']['records'][str(actor_handle)], orphan.hex())

    def test_uncached_procedural_random_arrivals_match_native(self):
        with gzip.open(ROOT / 'analysis/recovery/episode-1-global-cache-arena-regression.json.gz', 'rt') as stream:
            source = json.load(stream)['state']
        for destination in (6, 10, 14, 20):
            for difficulty, clock in ((0, '1993-08-07T14:22:09+00:00'), (3, '2026-11-14T23:59:59+00:00')):
                with self.subTest(destination=destination, difficulty=difficulty, clock=clock):
                    data = bytearray.fromhex(source['data'])
                    struct.pack_into('<HH', data, 0x3d8c + destination * 36, 0, 0)
                    struct.pack_into('<H', data, 0x4c60, difficulty)
                    caches = dict(source['levelCaches'], memory=dict(source['levelCaches']['memory']))
                    caches['memory'].pop(str(destination), None)
                    state = dict(source, data=data.hex(), levelCaches=caches)
                    native, managed = self.compare(dict(operation='level-enter', state=state,
                        input=dict(level=destination, entry=65535, localDateTime=clock)),
                        logical_heap_handles=True, allowed_data_differences=range(0x4140, 0x4144))
                    self.assertEqual(struct.unpack_from('<H', bytes.fromhex(native['state']['data']), 0x96)[0], destination)
                    self.assertIsNone(managed.get('unsupported'))

    def test_normal_explicit_procedural_entries_match_native_loader(self):
        with gzip.open(ROOT/'analysis/recovery/episode-1-global-cache-arena-regression.json.gz','rt') as stream:
            original=json.load(stream)['state']
        for destination in (6,10,14,20):
            for cached in (False,True):
                source=original
                if cached and destination==20:
                    entered=step(dict(operation='level-enter',state=source,input=dict(level=20,entry=65535)))
                    source=step(dict(operation='level-enter',state=entered['state'],input=dict(level=16,entry=65535)))['state']
                for difficulty,clock in ((0,'1993-08-07T14:22:09+00:00'),(3,'2026-11-14T23:59:59+00:00')):
                    for entry in ((0,2) if destination==10 else (0,1)):
                        with self.subTest(destination=destination,cached=cached,difficulty=difficulty,entry=entry):
                            data=bytearray.fromhex(source['data']);struct.pack_into('<H',data,0x4c60,difficulty)
                            caches=dict(source['levelCaches'],memory=dict(source['levelCaches']['memory']))
                            if not cached:
                                struct.pack_into('<HH',data,0x3d8c+destination*36,0,0)
                                caches['memory'].pop(str(destination),None)
                            state=dict(source,data=data.hex(),levelCaches=caches)
                            native,managed=self.compare(dict(operation='level-enter',state=state,
                                input=dict(level=destination,entry=entry,localDateTime=clock)),logical_heap_handles=True,
                                allowed_data_differences=range(0x4140,0x4144))  # Existing stock-GDI selection latches.
                            after=bytes.fromhex(native['state']['data']);point=0x3d92+destination*36+entry*4
                            self.assertEqual(after[0x4d1c:0x4d1e],after[point:point+2])
                            self.assertIsNone(managed['unsupported'])
        #0494 consumes every explicit index0..5 directly, including unused0,0 rows;
        #public stair/event callers separately authorize a live connection at its tile.
        for cached in (False,True):
            data=bytearray.fromhex(original['data'])
            caches=dict(original['levelCaches'],memory=dict(original['levelCaches']['memory']))
            if not cached:
                struct.pack_into('<HH',data,0x3d8c+14*36,0,0);caches['memory'].pop('14')
            state=dict(original,data=data.hex(),levelCaches=caches)
            for entry in range(6):
                with self.subTest(allEntries=entry,cached=cached):
                    native,_=self.compare(dict(operation='level-enter',state=state,input=dict(level=14,entry=entry,
                        localDateTime='1993-08-07T14:22:09+00:00')),logical_heap_handles=True,
                        allowed_data_differences=range(0x4140,0x4144))  # Existing stock-GDI selection latches.
                    after=bytes.fromhex(native['state']['data']);point=0x3d92+14*36+entry*4
                    self.assertEqual(after[0x4d1c:0x4d1e],after[point:point+2])
        data=bytearray.fromhex(original['data']);token=1
        struct.pack_into('<HH',data,0x3d8c+14*36,0,token)
        caches=dict(original['levelCaches'],memory=dict(original['levelCaches']['memory']))
        caches.update(disk={str(token):caches['memory'].pop('14')},nextDiskCacheToken=2)
        self.compare(dict(operation='level-enter',state=dict(original,data=data.hex(),levelCaches=caches),
            input=dict(level=14,entry=2)),logical_heap_handles=True,
            allowed_data_differences=(0x08fe,0x0a4e,0x0a4f,*range(0x4140,0x4144)))  # Existing disk CRT cursor/GDI fields.

    def test_explicit_procedural_entry_preserves_named_atomic_operation_refusals(self):
        with gzip.open(ROOT/'analysis/recovery/episode-1-global-cache-arena-regression.json.gz','rt') as stream:
            original=json.load(stream)['state']
        for scenario in ('regeneration','unresolved-disk','orphan-memory'):
            with self.subTest(scenario=scenario):
                data=bytearray.fromhex(original['data'])
                caches=dict(original['levelCaches'],memory=dict(original['levelCaches']['memory']))
                if scenario!='orphan-memory':caches['memory'].pop('14')
                struct.pack_into('<HH',data,0x3d8c+14*36,0,1 if scenario=='unresolved-disk' else 0)
                struct.pack_into('<H',data,0x486,int(scenario=='regeneration'))
                state=dict(original,data=data.hex(),levelCaches=caches)
                result=self.managed_step(dict(operation='level-enter',state=state,input=dict(level=14,entry=0)))
                self.assertIn('regeneration' if scenario=='regeneration' else 'described level-cache payload',result['unsupported'])
                self.assertEqual(result['state'],state);self.assertEqual(result['randomDraws'],[])

    def test_cached_random_level_arrivals_match_native(self):
        with gzip.open(ROOT / 'analysis/recovery/episode-1-global-cache-arena-regression.json.gz', 'rt') as stream:
            state = json.load(stream)['state']
        for destination in (6, 10, 14):
            with self.subTest(destination=destination):
                native, managed = self.compare(dict(operation='level-enter',
                    input=dict(level=destination, entry=65535), state=state), logical_heap_handles=True,
                    allowed_data_differences=range(0x4140, 0x4144))
                self.assertEqual(struct.unpack_from('<H', bytes.fromhex(native['state']['data']), 0x96)[0], destination)

    def test_forced_disk_cache_whole_transition_matches_native(self):
        with gzip.open(ROOT / 'analysis/recovery/episode-1-global-cache-arena-regression.json.gz', 'rt') as stream:
            source = json.load(stream)['state']
        data = bytearray.fromhex(source['data'])
        source_area = struct.unpack_from('<H', data, 0x96)[0]
        struct.pack_into('<H', data, 0x4c6e, 1)
        state = dict(source, data=data.hex())
        for destination in (14, source_area):
            native, managed = self.compare(dict(operation='level-enter', state=state,
                input=dict(level=destination, entry=65535)), logical_heap_handles=True,
                allowed_data_differences=(0x08fe, 0x0a4e, 0x0a4f, *range(0x4140, 0x4144)))
            self.assertEqual(struct.unpack_from('<H', bytes.fromhex(native['state']['data']), 0x96)[0], destination)
            self.assertTrue(native['state']['levelCaches']['disk'])
            state = managed['state']

    def test_native_disk_cache_writer_round_trip_and_initial_allocation_fallback(self):
        # Original10b0:24c2 writes the file; this is not a memory-cache proxy.
        # Allocation failure is native-only evidence, not managed OS-failure parity.
        with gzip.open(ROOT / 'analysis/recovery/episode-1-global-cache-arena-regression.json.gz', 'rt') as stream:
            source = json.load(stream)['state']
        initial = bytes.fromhex(source['data'])
        source_area = struct.unpack_from('<H', initial, 0x96)[0]
        ordinary = step(dict(operation='level-enter', state=source, input=dict(level=14, entry=65535)))
        expected_payload = ordinary['state']['levelCaches']['memory'][str(source_area)]
        for initial_failure in (False, True):
            with self.subTest(initialGlobalAllocFailure=initial_failure):
                data = bytearray(initial)
                if not initial_failure: struct.pack_into('<H', data, 0x4c6e, 1)
                inputs = dict(level=14, entry=65535)
                if initial_failure: inputs['failInitialCacheAllocation'] = True
                written = step(dict(operation='level-enter', state=dict(source, data=data.hex()), input=inputs))
                after = bytes.fromhex(written['state']['data'])
                memory, token = struct.unpack_from('<HH', after, 0x3d8c + source_area * 36)
                self.assertEqual(memory, 0)
                self.assertEqual(token, 1)
                self.assertNotIn(str(source_area), written['state']['levelCaches']['memory'])
                self.assertEqual(written['state']['levelCaches']['disk'], {'1': expected_payload})
                self.assertEqual(written['state']['levelCaches']['nextDiskCacheToken'], 2)
                # A second independent native invocation reopens the emitted bytes,
                # consumes/deletes token1 and writes the floor being left as token2.
                restored = step(dict(operation='level-enter', state=written['state'],
                    input=dict(level=source_area, entry=65535)))
                self.assertEqual(struct.unpack_from('<H', bytes.fromhex(restored['state']['data']), 0x96)[0], source_area)
                self.assertNotIn('1', restored['state']['levelCaches']['disk'])
                self.assertEqual(restored['state']['levelCaches']['nextDiskCacheToken'], 2 if initial_failure else 3)
                closes = [event for event in restored['nativeCacheFileOperations'] if event['operation'] == 'close']
                self.assertEqual(len(closes), 1 if initial_failure else 2)
                # Forced-disk writer then reader must reuse the released FILE slot.
                self.assertEqual(len({event['stream'] for event in closes}), 1)
                restored_data = bytes.fromhex(restored['state']['data'])
                self.assertTrue(all(restored_data[event['stream'] + 6] == 0 for event in closes))

    def test_native_disk_cache_token_cursor_wraps_after_ffff(self):
        with gzip.open(ROOT/'analysis/recovery/episode-1-global-cache-arena-regression.json.gz','rt') as stream:
            source=json.load(stream)['state']
        data=bytearray.fromhex(source['data']);area=struct.unpack_from('<H',data,0x96)[0]
        struct.pack_into('<H',data,0x4c6e,1)
        source=dict(source,data=data.hex(),levelCaches=dict(source['levelCaches'],nextDiskCacheToken=65535))
        written=step(dict(operation='level-enter',state=source,input=dict(level=14,entry=65535)))
        self.assertEqual(struct.unpack_from('<H',bytes.fromhex(written['state']['data']),0x3d8e+area*36)[0],65535)
        self.assertIn('65535',written['state']['levelCaches']['disk'])
        self.assertEqual(written['state']['levelCaches']['nextDiskCacheToken'],1)
        restored=step(dict(operation='level-enter',state=written['state'],input=dict(level=area,entry=65535)))
        self.assertNotIn('65535',restored['state']['levelCaches']['disk'])
        self.assertIn('1',restored['state']['levelCaches']['disk'])
        self.assertEqual(restored['state']['levelCaches']['nextDiskCacheToken'],2)

    def test_native_disk_cache_short_write_deletes_partial_file_and_clears_token(self):
        # Native-only file-system failure proof, not a managed production failure hook.
        with gzip.open(ROOT / 'analysis/recovery/episode-1-global-cache-arena-regression.json.gz', 'rt') as stream:
            source = json.load(stream)['state']
        data = bytearray.fromhex(source['data'])
        source_area = struct.unpack_from('<H', data, 0x96)[0]
        struct.pack_into('<H', data, 0x4c6e, 1)
        for limit in (0, 3, 20, 100):
            with self.subTest(bytesBeforeShortWrite=limit):
                failed = step(dict(operation='level-enter', state=dict(source, data=data.hex()),
                    input=dict(level=14, entry=65535, cacheWriteFailureAfterBytes=limit)))
                writes = [event for event in failed['nativeCacheFileOperations'] if event['operation'] == 'write']
                self.assertEqual(sum(event['written'] for event in writes), limit)
                self.assertLess(writes[-1]['written'], writes[-1]['requested'])
                self.assertEqual(writes[-1]['result'], 0)
                self.assertEqual(failed['nativeCacheFileOperations'][-2:], [
                    dict(operation='close', path='CW0001.TMP', stream=failed['nativeCacheFileOperations'][-2]['stream']),
                    dict(operation='delete', path='CW0001.TMP', bytes=limit)])
                self.assertEqual(failed['state']['levelCaches']['disk'], {})
                self.assertEqual(struct.unpack_from('<HH', bytes.fromhex(failed['state']['data']),
                    0x3d8c + source_area * 36), (0, 0))

    def test_disk_cached_random_level_arrival_matches_native(self):
        with gzip.open(ROOT / 'analysis/recovery/episode-1-global-cache-arena-regression.json.gz', 'rt') as stream:
            state = json.load(stream)['state']
        data = bytearray.fromhex(state['data']); destination, token = 14, 1
        struct.pack_into('<2H', data, 0x3d8c + destination * 36, 0, token)
        caches = dict(state['levelCaches'], memory=dict(state['levelCaches']['memory']))
        caches.update(disk={str(token): caches['memory'].pop(str(destination))}, nextDiskCacheToken=2)
        state = dict(state, data=data.hex(), levelCaches=caches)
        # CRT stream bookkeeping and GDI latches, as in the disk-cache Rune comparison.
        native, managed = self.compare(dict(operation='level-enter', input=dict(level=destination, entry=65535), state=state),
            logical_heap_handles=True, allowed_data_differences=(0x08fe, 0x0a4e, 0x0a4f, *range(0x4140, 0x4144)))
        self.assertEqual(struct.unpack_from('<H', bytes.fromhex(native['state']['data']), 0x96)[0], destination)
        self.assertNotIn(str(token), managed['state']['levelCaches']['disk'])

    def test_uncached_random_arrival_preserves_named_regeneration_and_cache_refusals(self):
        with gzip.open(ROOT / 'analysis/recovery/episode-1-global-cache-arena-regression.json.gz', 'rt') as stream:
            source = json.load(stream)['state']
        for scenario in ('regeneration', 'unresolved-disk', 'orphan-memory'):
            with self.subTest(scenario=scenario):
                data = bytearray.fromhex(source['data'])
                caches = dict(source['levelCaches'], memory=dict(source['levelCaches']['memory']))
                if scenario != 'orphan-memory': caches['memory'].pop('14')
                struct.pack_into('<HH', data, 0x3d8c + 14 * 36, 0, 1 if scenario == 'unresolved-disk' else 0)
                struct.pack_into('<H', data, 0x486, int(scenario == 'regeneration'))
                state = dict(source, data=data.hex(), levelCaches=caches)
                result = self.managed_step(dict(operation='level-enter', state=state, input=dict(level=14, entry=65535)))
                self.assertIn('regeneration' if scenario == 'regeneration' else 'described level-cache payload', result['unsupported'])
                self.assertEqual(result['state'], state); self.assertEqual(result['randomDraws'], [])

    def test_cached_random_arrival_missing_payload_refuses_atomically(self):
        with gzip.open(ROOT / 'analysis/recovery/episode-1-global-cache-arena-regression.json.gz', 'rt') as stream:
            state = json.load(stream)['state']
        caches = dict(state['levelCaches'], memory=dict(state['levelCaches']['memory']))
        del caches['memory']['14']
        state = dict(state, levelCaches=caches)
        response = self.managed_step(dict(operation='level-enter', input=dict(level=14, entry=65535), state=state))
        self.assertIsNotNone(response['unsupported'])
        self.assertEqual(response['state'], state)
        self.assertEqual(response['randomDraws'], [])

    def test_cached_random_level_twenty_arrival_matches_native(self):
        save = (ROOT / 'evidence/ghidra/application-save-generated-level19-episode-1.bin').read_bytes()
        state = self.managed_step(dict(operation='application-save-state',
            input=dict(save=base64.b64encode(save).decode('ascii'))))['state']
        for destination, entry in ((20, 0), (19, 2), (20, 65535)):
            native, managed = self.compare(dict(operation='level-enter',
                input=dict(level=destination, entry=entry), state=state), logical_heap_handles=True,
                allowed_data_differences=range(0x4140, 0x4144))
            self.assertEqual(struct.unpack_from('<H', bytes.fromhex(native['state']['data']), 0x96)[0], destination)
            state = native['state']

    def test_bad_batch_row_does_not_terminate_managed_driver(self):
        self.managed.stdin.write('{}\n')
        self.managed.stdin.flush()
        response = json.loads(self.managed.stdout.readline())
        self.assertIn('error', response)
        self.assertIsNone(self.managed.poll())

    def test_native_setup_has_no_evidence_writes(self):
        global DENY_EVIDENCE_WRITES
        DENY_EVIDENCE_WRITES = True
        try:
            with self.assertRaisesRegex(RuntimeError, 'attempted to write evidence'):
                # Audit the attempted open without creating a file.
                sys.audit('open', str(ROOT / 'evidence/forbidden-test-output'), 'w', os.O_WRONLY)
        finally:
            DENY_EVIDENCE_WRITES = False

if __name__ == '__main__':
    unittest.main()
