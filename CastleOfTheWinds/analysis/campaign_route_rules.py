"""Pure movement decisions shared by the public campaign probe and its tests."""

DIRECTIONS = ((0, -1), (1, -1), (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1))


def normalize_incidental_viewport(native_data, managed_data):
    # HTTP sessions omit DUNGEONWNDPROC's view-margin initialization; these four words only bound the drawn viewport.
    for offset in (0x3d84, 0x4be8, 0x4dde, 0x3cf6):
        native_data[offset:offset + 2] = managed_data[offset:offset + 2]


def canonicalize_record_handles(handle, record, handles):
    entity = (len(record) >= 34 and len(record) == 34 + record[18] * 4 and
              int.from_bytes(record[28:30], 'little') == handle)
    if entity:
        for offset in (8, 28):
            value = int.from_bytes(record[offset:offset + 2], 'little')
            if value in handles:
                record[offset:offset + 2] = handles[value].to_bytes(2, 'little')
        return
    container_children = set()
    if len(record) >= 45 and record[9] & 0x80:
        count = int.from_bytes(record[36:38], 'little')
        container_children = {43 + index * 5 for index in range(count)}
    for offset in range(0, len(record) - 1, 2):
        if offset in container_children:
            continue
        value = int.from_bytes(record[offset:offset + 2], 'little')
        if value in handles:
            record[offset:offset + 2] = handles[value].to_bytes(2, 'little')
    if len(record) >= 45 and record[9] & 0x80:
        count = int.from_bytes(record[36:38], 'little')
        for index in range(count):
            offset = 43 + index * 5
            value = int.from_bytes(record[offset:offset + 2], 'little')
            if value == 0:
                continue
            if value not in handles:
                raise AssertionError(('Unresolved container child handle', value))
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
