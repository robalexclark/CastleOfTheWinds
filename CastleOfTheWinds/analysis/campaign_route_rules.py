"""Pure movement decisions shared by the public campaign probe and its tests."""
from datetime import datetime,timezone

DIRECTIONS = ((0, -1), (1, -1), (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1))


def native_comparison_clock_matches(host, expected_utc):
    actual=datetime.fromisoformat(host['utcNow'].replace('Z','+00:00')).astimezone(timezone.utc)
    expected=datetime.fromisoformat(expected_utc.replace('Z','+00:00')).astimezone(timezone.utc)
    return actual==expected and host['offsetSeconds']==28800 and host['hasDaylight']


def normalize_incidental_viewport(native_data, managed_data):
    # HTTP sessions omit DUNGEONWNDPROC's view-margin initialization; these four words only bound the drawn viewport.
    for offset in (0x3d84, 0x4be8, 0x4dde, 0x3cf6):
        native_data[offset:offset + 2] = managed_data[offset:offset + 2]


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
