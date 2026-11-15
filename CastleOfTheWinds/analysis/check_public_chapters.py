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



def bank_deposit(base, prepared_save):
    loaded = request(base, '/api/games/load', prepared_save, 'application/octet-stream')
    prefix = '/api/games/' + loaded['id']
    initial = loaded['state']
    scene = request(base, prefix + '/scene')['scene']
    bank = next(obj['position'] for obj in scene['objects'] if obj['state'][5] >> 2 == 2)
    delta = (bank['x'] - initial['x'], bank['y'] - initial['y'])
    directions = ((0,-1),(1,-1),(1,0),(1,1),(0,1),(-1,1),(-1,0),(-1,-1))
    action = directions.index(delta) + 1
    if initial['area'] != 7 or initial['wallet'] == 0:
        raise AssertionError('Composed bank component must have spendable funds at the original town bank')

    def rejected(path, body, status, expected):
        try:
            request(base, prefix + path, body)
        except RuntimeError as error:
            if f'HTTP {status}:' not in str(error):
                raise
        else:
            raise AssertionError('Pending bank dialog admitted ' + path)
        if request(base, prefix)['state'] != expected:
            raise AssertionError('Rejected bank command mutated its pending state')

    question = request(base, prefix + '/move', {'action': action})
    assert question['bankDeposit']['deposited'] is False
    assert question['clock'] == initial['clock'] and question['wallet'] == initial['wallet']
    assert 'deposit' in question['bankDeposit']['text'].lower()
    rejected('/save', None, 409, question)
    rejected('/move', {'action': 1}, 409, question)
    rejected('/spells/cast', {'index': 0}, 409, question)
    rejected('/bank/close', {}, 400, question)
    rejected('/bank/resolve', {}, 400, question)
    declined = request(base, prefix + '/bank/resolve', {'proceed': False})
    assert declined['bankDeposit'] is None
    assert (declined['x'],declined['y']) == (initial['x'],initial['y'])
    assert declined['wallet'] == initial['wallet'] and declined['bank'] == initial['bank']
    assert declined['clock'] > initial['clock']
    rejected('/bank/resolve', {'proceed': False}, 400, declined)

    question = request(base, prefix + '/move', {'action': action})
    assert question['clock'] == declined['clock']
    receipt = request(base, prefix + '/bank/resolve', {'proceed': True})
    assert receipt['bankDeposit']['deposited'] is True
    assert receipt['bankDeposit']['title'] == question['bankDeposit']['title']
    assert 'letter of credit' in receipt['bankDeposit']['text'].lower()
    assert receipt['wallet'] == 0 and receipt['bank'] == initial['bank'] + initial['wallet']
    assert receipt['clock'] == question['clock']
    rejected('/save', None, 409, receipt)
    rejected('/move', {'action': 1}, 409, receipt)
    rejected('/bank/resolve', {'proceed': True}, 400, receipt)
    completed = request(base, prefix + '/bank/close', {})
    assert completed['bankDeposit'] is None and completed['clock'] > receipt['clock']
    assert (completed['x'],completed['y']) == (initial['x'],initial['y'])
    assert completed['wallet'] == 0 and completed['bank'] == receipt['bank']
    rejected('/bank/close', {}, 400, completed)

    saved = request(base, prefix + '/save', binary_response=True)
    process, fresh_base = start_server()
    try:
        restored = request(fresh_base, '/api/games/load', saved, 'application/octet-stream')['state']
        for key in ('area','x','y','clock','health','mana','wallet','bank','bankDeposit'):
            if restored[key] != completed[key]:
                raise AssertionError('Fresh-process bank save changed ' + key)
    finally:
        stop_server(process)
    return {'confirmationDeclined': True, 'receiptBeforeTimeAdvance': True,
            'modalCommandsAtomic': True, 'bankCredit': completed['bank'],
            'freshProcessCreditPreserved': True}


def container_inventory(base, prepared_save):
    loaded = request(base, '/api/games/load', prepared_save, 'application/octet-stream')
    prefix = '/api/games/' + loaded['id']
    initial = loaded['state']
    chest = next(item for item in initial['bag'] if item['canOpen'])
    opened = request(base, prefix + '/items/container/open', {'handle': chest['handle']})
    nested = next(item for item in opened['container']['items'] if item['canOpen'])
    opened = request(base, prefix + '/items/container/open', {'handle': nested['handle']})
    if opened['container']['parentHandle'] != chest['handle']:
        raise AssertionError('Nested contents lost their accessible parent')
    backed = request(base, prefix + '/items/container/back', {})
    if backed['container']['handle'] != chest['handle']:
        raise AssertionError('Back did not restore the parent contents')
    opened = request(base, prefix + '/items/container/open', {'handle': nested['handle']})
    if opened['clock'] != initial['clock']:
        raise AssertionError('Container browsing advanced gameplay time')
    weapon = next(item for item in opened['container']['items'] if not item['canOpen'])
    if any(item['handle'] == weapon['handle'] for item in initial['bag']):
        raise AssertionError('Nested equipment was exposed as direct bag inventory')
    taken = request(base, prefix + '/items/container/take', {'handle': weapon['handle']})
    if taken['clock'] != initial['clock'] + 100 or taken['container']['items']:
        raise AssertionError('Extraction did not charge100 or empty its source')
    if not any(item['handle'] == weapon['handle'] for item in taken['bag']):
        raise AssertionError('Extracted item did not enter the ordinary bag')
    closed = request(base, prefix + '/items/container/close', {})
    if closed['container'] is not None:
        raise AssertionError('Container contents did not close')
    for endpoint, body in (('open', {'handle': 65534}), ('take', {'handle': weapon['handle']})):
        try:
            request(base, prefix + '/items/container/' + endpoint, body)
        except RuntimeError as error:
            if 'HTTP 400' not in str(error):
                raise
        else:
            raise AssertionError('Inaccessible or stale container command was accepted')
    after_refusals = request(base, prefix)['state']
    if after_refusals != closed:
        raise AssertionError('Rejected container command changed the public state')
    equipped = next(slot for slot in closed['equipment'] if slot['slot'] == 2)
    if equipped['handle']:
        request(base, prefix + '/equipment/unequip', {'slot': 2})
    equipped_state = request(base, prefix + '/equipment/equip', {'handle': weapon['handle']})
    if next(slot for slot in equipped_state['equipment'] if slot['slot'] == 2)['handle'] != weapon['handle']:
        raise AssertionError('Extracted equipment did not use the existing equipment flow')
    saved = request(base, prefix + '/save', binary_response=True)
    process, fresh_base = start_server()
    try:
        fresh_loaded = request(fresh_base, '/api/games/load', saved, 'application/octet-stream')
        restored = fresh_loaded['state']
        for field in ('area', 'x', 'y', 'clock', 'level', 'health', 'mana'):
            if restored[field] != equipped_state[field]:
                raise AssertionError('Fresh-process container save changed ' + field)
        if next(slot for slot in restored['equipment'] if slot['slot'] == 2)['name'] != next(slot for slot in equipped_state['equipment'] if slot['slot'] == 2)['name']:
            raise AssertionError('Fresh-process save lost the extracted equipment')
        if restored['container'] is not None:
            raise AssertionError('Fresh-process loading restored a process-local contents window')
        fresh_prefix = '/api/games/' + fresh_loaded['id']
        chest = next(item for item in restored['bag'] if item['canOpen'])
        opened = request(fresh_base, fresh_prefix + '/items/container/open', {'handle': chest['handle']})
        nested = next(item for item in opened['container']['items'] if item['canOpen'])
        opened = request(fresh_base, fresh_prefix + '/items/container/open', {'handle': nested['handle']})
        if opened['container']['items']:
            raise AssertionError('Fresh-process save duplicated the extracted item in its old container')
    finally:
        stop_server(process)
    return {'nestedNavigation': True, 'ordinaryExtraction': True, 'transferTime': 100,
            'existingEquipmentFlow': True, 'freshProcessOwnershipPreserved': True}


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
        bank = bank_deposit(base, args.prepared_save.with_name('bank-deposit.sav').read_bytes())
        containers = container_inventory(base, args.prepared_save.with_name('container-inventory.sav').read_bytes())
        ending = open_ending_flow(base, args.prepared_save.read_bytes())
        if ending['phase'] != 'save' or ending['page']['id'] != 15:
            raise AssertionError('Prepared public ending did not reach page15 Save As')
        if ending['completed']['deathReason'] != 'A Total Winner':
            raise AssertionError('Prepared public ending did not resolve the winner text')
        print(json.dumps({
            'result': 'bounded-public-chapters-pass',
            'opening': opening,
            'containers': containers,
            'bank': bank,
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
