"""Pure movement decisions shared by the public campaign probe and its tests."""
from datetime import datetime,timezone
import struct

DIRECTIONS = ((0, -1), (1, -1), (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1))

def is_synchronous_healing_item(raw):
    healing={(1,2):(20,8),(1,10):(40,16),(1,16):(60,24),(1,27):(100,32),(2,5):(20,8),(2,31):(40,16)}
    percentage,minimum=healing.get((raw[0],raw[1]),(0,0)) if len(raw)>=2 else (0,0)
    return len(raw)==22 and percentage!=0 and raw[10]==0x11 and raw[8]&0x14==0x14 and raw[8]&0xc0==0x40 and \
        raw[13]==0x10 and struct.unpack_from('<H',raw,12)[0]&0x3ff==100 and \
        struct.unpack_from('<HH',raw,16)==(percentage,minimum) and struct.unpack_from('<H',raw,14)[0]==0 and \
        struct.unpack_from('<H',raw,20)[0]==0


def native_comparison_clock_matches(host, expected_utc):
    actual=datetime.fromisoformat(host['utcNow'].replace('Z','+00:00')).astimezone(timezone.utc)
    expected=datetime.fromisoformat(expected_utc.replace('Z','+00:00')).astimezone(timezone.utc)
    return actual==expected and host['offsetSeconds']==28800 and host['hasDaylight']


def normalize_incidental_viewport(native_data, managed_data):
    # HTTP sessions omit DUNGEONWNDPROC's view-margin initialization; these four words only bound the drawn viewport.
    for offset in (0x3d84, 0x4be8, 0x4dde, 0x3cf6):
        native_data[offset:offset + 2] = managed_data[offset:offset + 2]


def normalize_actor_refresh_latch(native_data, managed_data, refresh_calls):
    if refresh_calls and native_data[0x4142] == 1 and managed_data[0x4142] == 0:
        native_data[0x4142] = 0
        return True
    return False


def normalize_native_bitmap_handles(native_data, managed_data):
    offsets = range(0x4e04, 0x4e1a, 2)
    if (all(native_data[offset:offset + 2] == b'\x34\x12' for offset in offsets) and
            all(managed_data[offset:offset + 2] == b'\0\0' for offset in offsets)):
        for offset in offsets:
            native_data[offset:offset + 2] = managed_data[offset:offset + 2]
        return True
    return False


def is_container_record(record):
    if len(record) < 45 or not record[9] & 0x80:
        return False
    count = int.from_bytes(record[36:38], 'little')
    capacity = int.from_bytes(record[38:40], 'little')
    if count > capacity:
        return False
    for index in range(count):
        offset = 43 + index * 5
        if offset + 2 > len(record) or int.from_bytes(record[offset:offset + 2], 'little') % 2:
            return False
    return True


def floor_item_tiles(scene, data, records, kind, subtype):
    tiles = []
    for obj in scene['objects']:
        index = obj['index']
        map_handle = int.from_bytes(data[0x4960 + index * 2:0x4962 + index * 2], 'little')
        map_record = records[map_handle]
        if len(map_record) != 8 or int.from_bytes(map_record[:2], 'little') != 0 or map_record[4:8] != b'\0' * 4:
            continue
        container_handle = int.from_bytes(map_record[2:4], 'little')
        if not container_handle:
            continue
        container = records[container_handle]
        if not is_container_record(container):
            continue
        count = int.from_bytes(container[36:38], 'little')
        for slot in range(count):
            item_handle = int.from_bytes(container[43 + slot * 5:45 + slot * 5], 'little')
            item = records[item_handle]
            if item[:2] == bytes((kind, subtype)):
                tiles.append((obj['position']['x'], obj['position']['y']))
                break
    return tiles


def secret_door_search_positions(door, width, height):
    x, y = door
    return [(x + dx, y + dy) for dx, dy in ((0, -1), (1, 0), (0, 1), (-1, 0))
            if 0 <= x + dx < width and 0 <= y + dy < height]


def can_rest_for_health(player, actors):
    return player['health'] < player['maximumHealth'] and not any(
        (actor['state'][0] or actor['state'][1]) and
        max(abs(actor['position']['x'] - player['x']), abs(actor['position']['y'] - player['y'])) <= 4
        for actor in actors)


def magic_arrow_unvalidated_death(stage, player, reason):
    return {'status': 'unvalidated', 'nativeOperation': '10a8:00e4 -> 10a8:0332 -> 10a8:13fe',
            'limitation': 'The dynamic native/managed campaign comparator does not drive Magic Arrow cast, target and projectile completion from this state.',
            'stage': stage,
            'before': {key: player.get(key) for key in ('area', 'x', 'y', 'health', 'maximumHealth', 'mana')},
            'deathReason': reason}


def canonicalize_record_handles(handle, record, handles):
    if record.endswith(b'\0') and all(32 <= value < 127 for value in record[:-1]):
        return
    entity = (len(record) >= 34 and len(record) == 34 + record[18] * 4 and
              int.from_bytes(record[28:30], 'little') == handle)
    if entity:
        for offset in (8, 28):
            value = int.from_bytes(record[offset:offset + 2], 'little')
            if value in handles:
                record[offset:offset + 2] = handles[value].to_bytes(2, 'little')
        return
    if is_container_record(record):
        count = int.from_bytes(record[36:38], 'little')
        # Factory fields copied from the definitions table are values, even when they equal live handles.
        definition_words = (set(range(12, 36, 2)) if record[0] == 16 else
                            {2, 4, *range(12, 28, 2)})
        child_words = set()
        for index in range(count):
            offset = 43 + index * 5
            child_words.update((offset - 1, offset))
            value = int.from_bytes(record[offset:offset + 2], 'little')
            if value == 0:
                continue
            if value not in handles:
                raise AssertionError(('Unresolved container child handle', value))
            record[offset:offset + 2] = handles[value].to_bytes(2, 'little')
        for offset in range(0, len(record) - 1, 2):
            if offset in definition_words or offset in child_words:
                continue
            value = int.from_bytes(record[offset:offset + 2], 'little')
            if value in handles:
                record[offset:offset + 2] = handles[value].to_bytes(2, 'little')
        return
    # Container child handles start at odd byte 43 and overlap the aligned word at 42.
    for offset in range(0, len(record) - 1, 2):
        value = int.from_bytes(record[offset:offset + 2], 'little')
        if value in handles:
            record[offset:offset + 2] = handles[value].to_bytes(2, 'little')


def adjacent_actor_action(player, objects):
    x, y = player['x'], player['y']
    actors = [obj for obj in objects if (obj['state'][0] or obj['state'][1]) and
              max(abs(obj['position']['x'] - x), abs(obj['position']['y'] - y)) == 1]
    if not actors:
        return None
    actor = min(actors, key=lambda obj: (obj['position']['y'], obj['position']['x']))
    offset = (actor['position']['x'] - x, actor['position']['y'] - y)
    return DIRECTIONS.index(offset) + 1
