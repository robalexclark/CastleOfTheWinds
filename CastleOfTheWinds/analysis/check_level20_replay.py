"""Diagnostic only. Replay the earned B/D0 checkpoint through public HTTP."""
import argparse
from hashlib import sha256
import json
import os
from pathlib import Path
import time

from campaign_route_rules import find_hrungnir
from check_public_save_restart import request, start_server, stop_server

CLOCK = '1993-08-08T14:22:09Z'
CHECKPOINT = '43dcfec3fa5bcdfc6897b6f6816b632e9687983c8206484daedfa5d3ac49fd99'
# Digit runs are movement actions. Guard shots use recorded coordinates. Boss shots follow the live actor.
ROUTE = """
shield 778777765555 phase 466787777655 phase 4555556665188888876777 phase 44455 phase 4444444665 phase 88777
rest shield 33 phase 3333 37,38 33 37,37 33 37,37 33 38,37 37,36 38,37 rest 37,36 38,36 37,36 38,36 38,37 heal rest phase rest snapshot
887777777777766 phase snapshot boss boss boss phase snapshot
use elixir use 3333333 phase boss boss boss phase
elixir use elixir use
phase boss boss 666 boss boss boss boss boss boss boss
close close 44333311876 get
phase amulet use close close close
use close
""".split()


def replay(base, checkpoint, output):
    loaded = request(base, '/api/games/load', checkpoint, 'application/octet-stream')
    path = '/api/games/' + loaded['id']
    state = loaded['state']
    pages = []

    def post(route, **body):
        nonlocal state
        state = request(base, path + route, body)
        if state['story']:
            pages.append(state['story']['id'])
        if state['deathReason']:
            raise AssertionError((route, state['deathReason']))

    for action in ROUTE:
        if action.isdigit():
            for direction in action:
                post('/move', action=int(direction))
        elif action == 'snapshot':
            # Match the three intermediate Save requests that refresh the active floor cache.
            request(base, path + "/save", binary_response=True)
        elif action == 'rest':
            post('/move', action=80)
        elif action in ('elixir', 'amulet'):
            item = next(i for i in state['bag'] if
                        ('Amulet of Kings' in i['name'] if action == 'amulet' else
                         i['name'] in ('A Potion', 'Elixir of Heal Medium Wounds')))
            post('/items/transfer', handle=item['handle'], destination='hand')
        elif action == 'use':
            post('/items/use', selectionIndex=7)
        elif action == 'get':
            post('/items/get')
        elif action == 'close':
            post('/story/close')
            if not state['story'] and pages[-1] == 14:
                (output / 'pre-ending.sav').write_bytes(request(base, path + '/save', binary_response=True))
        elif action == 'boss' or ',' in action:
            if action == 'boss':
                scene = request(base, path + '/scene')['scene']
                records = request(base, '/__dev/games/' + loaded['id'] + '/step-state')['state']['records']
                (x, y), = find_hrungnir(scene, records)
            else:
                x, y = map(int, action.split(','))
            post('/spells/cast', index=3)
            post('/spells/target', castId=state['casting']['id'], x=x, y=y)
        else:
            post('/spells/cast', index={'shield': 5, 'phase': 4, 'heal': 0}[action])
        while cast := state['casting']:
            if cast['phase'] != 'animation' or cast['sequence'] >= 64:
                raise AssertionError((action, cast))
            if action in ('shield', 'heal', 'use'):
                time.sleep(1.05 if cast['sequence'] == 0 else 0.25)
            post('/spells/frame', castId=cast['id'], sequence=cast['sequence'])
        if state['story'] and state['story']['id'] == 15:
            (output / 'page15.json').write_text(json.dumps(state))

    if pages != [10, 11, 12, 13, 14, 15] or state['ending']['phase'] != 'save':
        raise AssertionError((pages, state['ending']))
    ending = request(base, path + '/save', binary_response=True)
    (output / 'ending.sav').write_bytes(ending)
    winner = request(base, path + '/story/ending', {'result': 1})
    (output / 'winner.json').write_text(json.dumps(winner))
    if winner['deathReason'] != 'A Total Winner':
        raise AssertionError(winner['deathReason'])
    for filename, expected in (
        ('pre-ending.sav', '4721c6e29074c1230960014addae461e68e9bb9cd79072261f5996182d69f479'),
        ('ending.sav', '5968f469fb243fc8f24b3eaa7881bd1d0ca6f41102e9e51aa0e92dae9e951edb'),
    ):
        digest = sha256((output / filename).read_bytes()).hexdigest()
        if digest != expected:
            raise AssertionError((filename, digest, expected))
    print('Diagnostic winner', pages, len(ending), sha256(ending).hexdigest())


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('checkpoint', type=Path)
    parser.add_argument('output', type=Path)
    args = parser.parse_args()
    data = args.checkpoint.read_bytes()
    if sha256(data).hexdigest() != CHECKPOINT:
        parser.error('Expected the earned a5c2dfc7 B/D0 deepest.sav')
    args.output.mkdir()
    os.environ['TZ'] = 'PST8PDT'
    server, address = start_server(CLOCK)
    try:
        replay(address, data, args.output)
    finally:
        stop_server(server)
