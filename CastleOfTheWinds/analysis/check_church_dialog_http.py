"""Exercise the Episode I temple modal through the public HTTP API."""
import json
import urllib.error
import urllib.request

import check_public_save_restart as public


def expect_conflict(url, body=None):
    data = None if body is None else json.dumps(body).encode()
    request = urllib.request.Request(url, data=data,
        headers={'Content-Type': 'application/json'} if data is not None else {})
    try:
        urllib.request.urlopen(request, timeout=10)
    except urllib.error.HTTPError as error:
        if error.code == 409:
            return
        raise AssertionError(f'{url} returned HTTP {error.code}, expected 409') from error
    raise AssertionError(f'{url} unexpectedly succeeded while the temple modal was open')


process, base = public.start_server()
try:
    game = public.request(base, '/api/games', {
        'attributes': [72, 45, 72, 41], 'female': False, 'startingSpell': 4})
    prefix = '/api/games/' + game['id']
    state = game['state']
    for _ in range(4):
        state = public.request(base, prefix + '/move', {'action': 5})
    state = public.request(base, prefix + '/move', {'action': 5})
    assert state['church']['name'] == 'Temple of Odin'
    assert any(service['id'] == 0xd2 and service['enabled'] and service['price'] == 1000
               for service in state['church']['services'])

    expect_conflict(base + prefix + '/save')
    expect_conflict(base + prefix + '/move', {'action': 5})
    assert public.request(base, prefix)['state'] == state

    state = public.request(base, prefix + '/church/service', {'id': 0xd2})
    assert state['church'] is not None and state['wallet'] == game['state']['wallet'] - 1000
    state = public.request(base, prefix + '/church/close', {})
    assert state['church'] is None

    save = public.request(base, prefix + '/save', binary_response=True)
    loaded = public.request(base, '/api/games/load', save, 'application/octet-stream')
    restored = public.request(base, '/api/games/' + loaded['id'])['state']
    assert restored['church'] is None and restored['wallet'] == state['wallet']
    assert restored['area'] == state['area'] and restored['bag'] == state['bag']
    print('PASS public temple flow: modal input/save guards, paid Rune service, close, and save/load.')
finally:
    public.stop_server(process)
