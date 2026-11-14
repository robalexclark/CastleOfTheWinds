"""Check bounded Episode I public chapters without claiming a completed campaign.

The prepared ending save is produced by the managed all suite. This check uses
only public HTTP commands; it never edits a game state or creates a fixture.
"""

import argparse
import hashlib
import json
import os
from pathlib import Path

from check_public_save_restart import open_ending_flow, request, start_server, stop_server


def opening_to_town(base):
    created = request(base, '/api/games', {
        'attributes': [45, 45, 45, 45], 'female': False,
        'difficulty': 0, 'startingSpell': 0,
    })
    prefix = '/api/games/' + created['id']
    state = created['state']
    if state['area'] != 0:
        raise AssertionError(f'New character started in area{state["area"]}')
    for _ in range(32):
        state = request(base, prefix + '/move', {'action': 1})
        if state['deathReason']:
            raise AssertionError(f'Opening route ended in death: {state["deathReason"]}')
        if state['area'] == 1:
            break
    else:
        raise AssertionError('Public movement did not connect the opening area to town')

    town_save = request(base, prefix + '/save', binary_response=True)
    reloaded = request(base, '/api/games/load', town_save, 'application/octet-stream')
    restored = request(base, '/api/games/' + reloaded['id'])['state']
    for field in ('area', 'x', 'y', 'clock', 'level', 'health', 'mana', 'wallet', 'bank'):
        if restored[field] != state[field]:
            raise AssertionError(f'Town save/load changed {field}')
    # Native save/load may reallocate item handles; compare item identity by its
    # player-visible properties rather than its process-local allocation number.
    for field in ('bag', 'equipment'):
        before = [{key: value for key, value in item.items() if key != 'handle'} for item in state[field]]
        after = [{key: value for key, value in item.items() if key != 'handle'} for item in restored[field]]
        if after != before:
            raise AssertionError(f'Town save/load changed {field}')
    return {
        'newCharacterReachedTown': True,
        'townSaveReloaded': True,
        'townSaveBytes': len(town_save),
        'townSaveSha256': hashlib.sha256(town_save).hexdigest(),
    }


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--prepared-save', type=Path,
                        default=Path(os.environ['COTW_PREPARED_ENDING_SAVE_PATH'])
                        if 'COTW_PREPARED_ENDING_SAVE_PATH' in os.environ else None,
                        help='temporary pre-ending save composed by the managed all suite')
    args = parser.parse_args()
    if args.prepared_save is None or not args.prepared_save.is_file():
        parser.error('a composed pre-ending save is required via --prepared-save or '
                     'COTW_PREPARED_ENDING_SAVE_PATH')

    process, base = start_server()
    try:
        opening = opening_to_town(base)
        ending = open_ending_flow(base, args.prepared_save.read_bytes())
        if ending['phase'] != 'save' or ending['page']['id'] != 15:
            raise AssertionError('Prepared public ending did not reach page15 Save As')
        if ending['completed']['deathReason'] != 'A Total Winner':
            raise AssertionError('Prepared public ending did not resolve the winner text')
        print(json.dumps({
            'result': 'bounded-public-chapters-pass',
            'opening': opening,
            'preparedEnding': {
                'page': ending['page']['id'], 'phase': ending['phase'],
                'winnerText': ending['completed']['deathReason'],
                'saveStreamBytes': len(ending['stream']),
                'saveStreamSha256': ending['streamSha256'],
            },
            'campaignComplete': False,
            'unverifiedConnection': 'new-character town -> Level6 parchment -> later floors -> acquired Hrungnir amulet',
        }))
    finally:
        stop_server(process)


if __name__ == '__main__':
    main()
