"""Sample 12 published Level 11 arrivals from a healed Level 10 save."""
import sys
from pathlib import Path

import check_public_save_restart as api
from check_episode_two_staff_restart import comparable_floor, load_floor


def comparable(state):
    return dict(comparable_floor(state), ground=[dict(item, handle=None) for item in state['ground']])


def sample(saved):
    process, base = api.start_server()
    try:
        path, _ = load_floor(base, saved)
        for action in [*map(int, '2282118878888887818877778888888886'), 10]:
            state = api.request(base, path + '/move', {'action': action})['state']
        assert state['level'] == 11
        frame = api.request(base, path + '/scene')['operations']
        assert frame and bool(state['deathReason']) == (state['health'] <= 0)
        if not state['deathReason']:
            stream = api.request(base, path + '/save', binary_response=True)
            again, other = load_floor(base, stream)
            assert comparable(other) == comparable(state)
            assert api.request(base, again + '/scene')['operations'] == frame
        return state['level'], state['health'], len(frame)
    finally:
        api.stop_server(process)


if __name__ == '__main__':
    api.DLL = api.ROOT / 'bin/GameDistribution/Release/net10.0/CastleOfTheWinds.dll'
    saved = Path(sys.argv[1]).read_bytes()
    failures = []
    for index in range(12):
        try:
            print(index, *sample(saved), flush=True)
        except Exception as error:
            print(index, 'FAILED', repr(error), flush=True)
            failures.append(index)
    if failures:
        sys.exit(f'Level 11 failures at samples {failures}')
