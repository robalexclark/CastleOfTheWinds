"""Pure movement decisions shared by the public campaign probe and its tests."""

DIRECTIONS = ((0, -1), (1, -1), (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1))


def adjacent_actor_action(player, objects):
    x, y = player['x'], player['y']
    actors = [obj for obj in objects if (obj['state'][0] or obj['state'][1]) and
              max(abs(obj['position']['x'] - x), abs(obj['position']['y'] - y)) == 1]
    if not actors:
        return None
    actor = min(actors, key=lambda obj: (obj['position']['y'], obj['position']['x']))
    offset = (actor['position']['x'] - x, actor['position']['y'] - y)
    return DIRECTIONS.index(offset) + 1
