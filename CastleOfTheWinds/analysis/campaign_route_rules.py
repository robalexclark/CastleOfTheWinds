"""Pure movement decisions shared by the public campaign probe and its tests."""

DIRECTIONS = ((0, -1), (1, -1), (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1))


def normalize_incidental_viewport(native_data, managed_data):
    # HTTP sessions omit DUNGEONWNDPROC's view-margin initialization; these four words only bound the drawn viewport.
    for offset in (0x3d84, 0x4be8, 0x4dde, 0x3cf6):
        native_data[offset:offset + 2] = managed_data[offset:offset + 2]


def adjacent_actor_action(player, objects):
    x, y = player['x'], player['y']
    actors = [obj for obj in objects if (obj['state'][0] or obj['state'][1]) and
              max(abs(obj['position']['x'] - x), abs(obj['position']['y'] - y)) == 1]
    if not actors:
        return None
    actor = min(actors, key=lambda obj: (obj['position']['y'], obj['position']['x']))
    offset = (actor['position']['x'] - x, actor['position']['y'] - y)
    return DIRECTIONS.index(offset) + 1
