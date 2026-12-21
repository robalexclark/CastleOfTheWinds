"""Episode II controls on an extracted Linux release, without development endpoints."""
import gzip
import hashlib
import json
import subprocess
import sys
from pathlib import Path

from check_browser_ending import Firefox, wait_for
from check_public_save_restart import port, request

STAIRS17 = '2333333333333333333333321111111123s111111111123311178877777777877777778877777677777777887777777'
STAIRS20 = '22444443333333333333333333333333288888818888777777777777781111111888'
STAIRS21 = '223333333211111122321111111155555555637373737777737373782245433111111111111188888111'
STAIRS22 = '6666666777777777777777777777776666667677788888'
STAIRS23 = (5, 5, 5, 42, 42, 5, 6, 6, 7, 8, 8, 1, 1)


SOUTH_TEN = [*'111666677', *[42] * 4, *'7777777775', *'6' * 14, 42, *'765', *[42] * 4,
             *'3' * 15, *'23333333333555555', *[42] * 4, *'5' * 8]

RANK_THREE_DESCENTS = {
    'west10-rank4': (SOUTH_TEN + ['7'] * 28, 10, 60676, 34, 14, 170),
    'east10-rank4': (SOUTH_TEN + [*'3333555', *[42] * 4, *'333333344', *'3' * 11, *'1' * 9, 10], 11, 63276, 34, 14, 170),
    'rank4-dart16': ([*'15666776766777777777555557888888888888887777776', 42, *'777775',
                      *[42] * 4, *'5' * 9, 10], 17, 76651, 34, 14, 170),
    'rank4-escape21': ([*'AAS3346555555555P5554444556765', *'3' * 16, *'444444PPP', 10], 22, 84626, 34, 7, 170),
    'rank5-book27': (list('7775'), 27, 108783, 38, 11, 542),
    "rank7-return27": (["7", "7", "F", 80, "F", 80] + list("6666F5557777FFF4433") + [10],
                       27, 317093, 36, 5, 1362),
    "rank7-shelter26": (["7", "7", "F", 80, "F", 80], 26, 316317, 36, 9, 1362),
    "rank7-pursuit26": (list("666666A") + ["uuuuu", "uuuu", "uuu", "uu"] + list("FFAAAAA66666") +
                        ["llll", "lll", "ll", "l", "l"], 26, 139495, 16, 1, 1362),
    "rank7-gate26": (["A"] * 11 + ["3", "3", "ullll", "llll", "lll", "ll"] + list("7766"), 26, 138277, 36, 12, 1362),
    "rank7-pair26": (["A"] * 10 + ["3", "3", "llll", "lll", "ll", "l"] + list("7766"), 26, 138227, 22, 10, 1362),
    "rank7-spent26": (["A"] * 10 + ["3", "3", "llll", "lll", "ll"] + list("7766"), 26, 138177, 36, 13, 1362),
    "rank7-fiend26": (["A"] * 11 + ["3", "3", "ullll", "llll"] + list("776666"), 26, 138249, 36, 18, 1362),
    "rank7-vamp26": (list("PPPSA") + ["l"] * 10, 26, 137311, 36, 2, 1362),
    "rank7-glyph26": (list("2222"), 26, 136561, 22, 14, 1297),
    "rank7-plate26": (["F"] * 10, 26, 136417, 27, 14, 1297),
    "rank7-bull26": (["F"] * 12 + ["u"], 26, 136567, 7, 9, 1297),
    "rank7-lightning26": (["k"], 26, 135967, 26, 21, 1297),
    "rank7-statue26": (list("A433") + ["ukk", "kk", "kk"] + ["k"] * 4, 26, 135917, 26, 24, 1297),
    "rank6-marble26": (list("AAAAAFFFFF333333333333333333333334332") + ["kkk", "kk"] + list("6778"), 26, 135409, 47, 13, 1245),
    "rank6-wolf26": (["A"] * 11 + ["bbhhh", "bhhh", "hhh", "hh", "h"], 26, 133693, 47, 12, 1245),
    "rank6-dark26": (["A"] * 10 + ["yyhhh", "yhhh", "hhh", "hh"] + ["h"] * 4, 26, 132893, 47, 0, 1217),
    "rank6-up26": (list("11111111117777777777677779"), 26, 131993, 47, 2, 1167),
    "rank6-hammer27": (["bhh"] * 4 + ["3", "hh", "h", "h", "h"] + list("77PPPAAPP"), 27, 131057, 47, 2, 1167),
    "rank6-east27": (list("22222211222233333333444333334555555AAAAAF55555"), 27, 130185, 47, 19, 1092),
    "rank6-gates27": (["1"] * 10, 27, 128445, 47, 10, 1092),
    "rank6-ice27": (list("AAAAF111111") + ["k" * n for n in range(7, 2, -1)] + list("AAAkkkAPPAAAAA"),
                    27, 128085, 47, 10, 1092),
    "rank6-corridor27": (list("AAAAAAAA55555577777F") + ["njj", "1", "jjj", "jj", "j", "j"] +
                         list("FFPP"), 27, 126669, 47, 3, 1032),
    "rank6-pile27": (["5"], 27, 125337, 47, 2, 957),
    "rank6-crash27": ([42, "5", "jjj", "jj", "jj"] + list("1111") + ["jjjj", "jjj", "jj", "j", "j"] +
                      list("55AAAPPPPP"), 27, 125308, 47, 2, 957),
    "rank6-sword27": ([], 27, 123633, 47, 17, 882),
    'rank6-west27': (list('AAAAAAAAAA77777787778777777777FFFFF66555555'), 27, 123533, 47, 17, 882),
    'rank6-ember27': (list('AAAFPAAA') + ['hhhhhhh'] * 8 + list('PPPP'), 27, 122083, 47, 2, 882),
    'rank6-giant27': (['hhhh', 'hhhh', 'hhh', 'hhh', 'hh'] + list('FPPPAAAAA'), 27, 121083, 47, 12, 822),
    'rank6-eastgate27': (list('21' + '3' * 9 + 'P'), 27, 120383, 47, 16, 822),
    'rank6-lure27': (list('RS1F33'), 27, 120058, 47, 17, 822),
    'rank6-identify27': (list('211'), 27, 119808, 47, 22, 822),
    'rank6-staff27': (list('433311117'), 27, 119633, 47, 22, 822),
    'rank6-flask27': (list('33333333344'), 27, 119408, 47, 22, 822),
    'rank6-shield27': ([], 27, 119133, 47, 22, 822),
    'rank6-iron27': (['A'] * 9 + list('3333334'), 27, 119033, 47, 22, 822),
    'rank6-adult27': (['5'] * 3 + ['llll', 'lll', 'll'] + list('6677777') + ['lllll', 'llll', 'lll', 'll', 'l', '3'], 27, 118408, 47, 4, 822),
    'rank6-armor27': (list('FPA'), 27, 117733, 47, 12, 767),
    'rank6-cross27': (list('334777777F884844PP4'), 27, 117483, 40, 12, 767),
    'rank6-fiend27': (list('FF' + 'A' * 11 + '133333333322') + [42, '3', '3', 'nnlllll', 'nlllll'] +
                      ['l' * n for n in (5, 4, 4, 3, 2, 1)] + list('776677777777') +
                      ['l' * n for n in range(7, 1, -1)] + list('8111111') +
                      ['jjjj', 'jjj', 'jj'] + list('FFAAAAAAP'), 27, 116908, 47, 15, 767),
    'rank6-white27': (list('PPPPF') + ['lllll', 'llll', 'lll'] + ['5'] * 7 +
                      ['kkkk', 'kkk', 'kk'] + ['3'] * 5 + ['hh'] + ['2'] * 4 +
                      ['bbh', 'bh', 'h'] + list('PPPP'), 27, 113508, 47, 3, 767),
    'rank6-green27': (['A'] * 11 + ['1'] * 18 + ['F', 'uulll', 'ulll', 'lll', 'll'] +
                      list('667') + ['ull', 'll', 'l'] + list('223333') + ['hhh', 'hh', 'h'],
                      27, 112158, 20, 22, 692),
    'rank5-mail27': (list('5554445346565'), 27, 110808, 35, 5, 602),
    'rank5-pit27': (list('RAAAAA67677777755555') + ['jjjjh', 'jjj', 'jj'] + ['j'] * 6 +
                    list('AAAAAPPPPP'), 27, 110383, 39, 5, 602),
    'rank5-cast27': (['R'], 27, 108833, 38, 8, 542),
    'rank5-withdraw27': (['7'] * 5 + ['j' * 8] * 3 + ['F', 'P'], 27, 108583, 39, 11, 542),
    'rank5-white27': (['7'] * 5 + ['j' * 8] * 6, 27, 108633, -11, 7, 542),
    'rank5-search27': (list('PP' + 'A' * 7 + '55777') + [42] + ['7'] * 6, 27, 108208, 37, 19, 542),
    'rank5-blade27': ('PP' + 'A' * 7 + '15151', 27, 107433, 28, 19, 542),
    'rank5-elemental27': (['1'] * 8 + ['j' * 15] * 8, 27, 106858, 28, 7, 542),
    'rank5-center27': ('A' * 12 + 'P333' + '5' * 7 + 'FFF111', 27, 106258, 38, 23, 482),
    'rank5-dust27': (['7'] * 6 + ['l' * 22] * 7, 27, 105108, 34, 3, 482),
    'rank5-north27': ('77' + '1' * 18 + '2' * 6 + '112222' + '3' * 8 + '444' + '3' * 9, 27, 104608, 35, 17, 442),
    'rank5-northwest27': ('PP' + '7' * 18 + '1' * 7 + '778' + '1' * 6, 27, 103308, 37, 17, 442),
    'rank5-trap27': ('PP' + '7' * 20 + '1' * 5, 27, 103083, 35, 17, 442),
    'rank5-acid27': (list('777888777' + 'A' * 8 + '7' * 10 + '8' + '7' * 6), 27, 102358, 28, 19, 442),
    'rank5-gate27': (list('777888777' + 'A' * 22 + '3334') + ['nnnn'] * 5, 27, 102958, -9, 37, 442),
    'rank5-fire27': (list('44444444AAAAAAAA77777777711') + ['k' * 12] * 9, 27, 101283, 37, 3, 442),
    'rank5-glyph27': ('5555515', 27, 100133, 29, 5, 367),
    'rank5-giant27': (['7', 'k' * 6, 'k' * 6] + list('5555555AAA') + ['k' * 13] * 3, 27, 100558, 15, 1, 367),
    'rank5-escape27': ('FFFFPPP111', 27, 99958, 39, 5, 367),
    'rank5-phase27': ('PFFFFF', 27, 99533, 39, 12, 367),
    'rank5-red27': (list('AAAA3333333433444333111') + ['k' * n for n in range(8, 4, -1)] +
                    [5] * 5 + ['k' * n for n in range(6, 0, -1)], 27, 99233, 32, 18, 367),
    'rank4-south27': ([42, 'S', 'S'] + [5] * 7 + [3, 3, 4, 5, 42, 42, 3, 3, 4] +
                      [3] * 27 + [5] * 11, 27, 97933, 29, 12, 267),
    'rank4-return27': ([*'111112', 42, *'33333PAAAAAA777776555555577777777777777777777777777778887777777766665566666655555555555'], 27, 94321, 34, 14, 267),
    'rank4-wizard27': (list('AAAAAA1111111111122222211222233333333444333333333333333333333333333311') + ['kkkkk'] * 5, 27, 89676, 29, 3, 267),
    'rank4-fire27': (list('11111111111222222112222333333334443311111111'), 27, 88551, 33, 1, 222),
    'rank4-27': ([*'AAAAAA1111', 'uuuu', 'uuu', 'uu', *'555555', 'kkkkk', 'kkkk', 'kkk',
                  *'55555', 'kkkkk', 'kkkk', 'kkkk'], 27, 87426, 34, 1, 222),
    'rank4-24': ([6, 6] + [3] * 21 + [5, 5] + [6] * 4, 27, 86301, 34, 7, 170),
    'rank4-23': ([*'33311111111778', 10], 24, 85576, 34, 7, 170),
    'rank4-22': ([4] * 4 + [5] * 10 + [3] * 7 + [10], 23, 85201, 34, 7, 170),
    'rank4-21': ('44445555555555543PPP', 21, 83051, 34, 8, 170),
    'rank4-20': ([5] * 5 + [1] * 4 + [10], 21, 82451, 34, 11, 170),
    'rank4-19': ([*'55577775556667777777666666666666655555533333333333334444', *[42] * 4,
                  *'3311PPP', 10], 20, 82201, 34, 11, 170),
    'rank4-18': ([*'2333333331111133334443333111111111111177777777777', 10], 19, 78101, 34, 14, 170),
    'rank4-17': ([4] * 7 + [10], 18, 76851, 34, 14, 170),
    'rank4-16': ([1], 16, 72051, 30, 14, 170),
    'rank4-15': ([3, 10], 16, 72026, 30, 14, 170),
    'rank4-14': ([*'11333333334', 42, *'3322111111', *'3' * 22, 2, 2, 10], 15, 71976, 29, 14, 170),
    'rank4-13': ([*'22211111', *[42] * 4, *'11', *'8' * 11, *'111', *'3' * 10, *'111',
                  *[42] * 4, *'11121111132222222', 10], 14, 70176, 26, 14, 170),
    'rank4-12': ([7, 7, 7, 7, 10], 13, 64401, 24, 14, 170),
    'rank4-11': ([*'6666777', *'1' * 26, *'3333', 10], 12, 64276, 24, 14, 170),
    'rank4-10': ('1', 10, 50176, 27, 14, 170),
    'trained170': ([*'AAAAAA5555533333332211311', 10], 10, 50151, 27, 14, 170),
    'wolf9-win': ([42, 42, *'AAAAAS11111PP11P1555657', 42, *'777SSS', *'6' * 12, 5], 9, 47926, 32, 14, 137),
    'recover27': ('444333332333333333333AAAAAAPPP333', 27, 68201, 25, 9, 105),
    'acid27': ('6AAAAAAP775433333335555555555', 27, 66776, 25, 12, 105),
    'northeast27': ('444333332333333333333332', 27, 67776, 3, 0, 105),
    'blue27': ('444333332333333333333333', 27, 67751, 3, 0, 105),
    'giant27': ([*'6P775433333335555555555', 42, 5, 5], 27, 67151, 2, 0, 105),
    'stair27': ('AAA9P', 26, 65326, 16, 9, 105),
    'escape27': ([9, 'P', 'P', 'S', 10, 4, 4, 5] + [7] * 19, 27, 65851, 16, 1, 105),
    'passage9': ((6, 5, 7, 42, 7, 7, 7, 6, 6, 6, 5, 10), 10, 45301, 25, 2, 89),
    'giant12': ([*'444666666666667677777777877777777777PPP76776776667', 10], 13, 48201, 14, 3, 89),
    'teleport13': ([8, 42, 42] + [7] * 15 + [10], 14, 49851, 17, 3, 89),
    'fall14': ((2, 1, 1, 1), 15, 49951, 17, 3, 89),
    'berserker16': ([*'4233332111111111', 10], 17, 52201, 11, 3, 89),
    'passage18': ([*'466666666668888887', 42, *'768888888781233211', 10], 19, 54026, 14, 3, 89),
    'passage26': ([*'444444666664544467777776678118', 10], 27, 65101, 8, 4, 105),
    'corridor25': ([*'333333333322222233218888881111', 42, *'777777777777711111111111111111111112111', 10], 26, 64301, 7, 4, 105),
    'passage24': ([*'56P5666667', 10], 25, 61326, 12, 4, 105),
    'passage23': ((4, 4, 3, 10), 24, 61001, 8, 5, 105),
    'passage22': ([*'222444443333211111', 10], 23, 60901, 25, 5, 105),
    'passage21': ([*'11877777776666677888', 10], 22, 60426, 25, 5, 105),
    'wight20': ([*'APAPAAP444444546555443333333333333333333344321128', 10], 21, 59901, 25, 5, 105),
    'creeper19': ([*'777777777766666667876666666666666666666', 42, 42, 42,
                   *'PPP66655555555555555555555332433443222224333333332243446', 10], 20, 58476, 3, 0, 105),
}


RETURN_CORRIDOR = '533333355333333333333333355555555555555555333333355555535555535333333335555555'
KEEP_APPROACH = '5555555555444443345555555'


def run(package, folder, saved=None, *, returned_keep=False, escape27=False):
    folder.mkdir()
    base = f'http://127.0.0.1:{port()}'
    env = {'CASTLE_HTTP_URL': base, 'HOME': str(folder), 'PATH': '', 'DOTNET_ROOT': str(folder),
           'Logging__LogLevel__Default': 'Warning'}
    with subprocess.Popen([package / 'CastleOfTheWinds'], cwd=folder, env=env) as server:
        try:
            def ready():
                if server.poll() is not None:
                    raise RuntimeError('Game exited during startup')
                try:
                    return request(base, '/api/episodes')
                except OSError:
                    return False
            wait_for(ready, 'Game startup')
            browser = Firefox(folder)
            try:
                if saved is None:
                    return play(browser, base, returned_keep)
                path, expected = saved
                browser.command('WebDriver:Navigate', {'url': base + '/episode-two.html'})
                if expected == 'diagnostic-import':
                    browser.command('WebDriver:ElementSendKeys', {
                        'id': browser.element('css selector', '#import-save'), 'text': str(path)})
                    browser.click('css selector', '#import-character')
                    wait_for(lambda: browser.script("return !document.querySelector('#story').hidden"), 'Import story')
                    browser.click('css selector', '#continue-story')
                    wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Enter town')
                    state = visible_state(browser)
                    assert (state['progress'], state['health'], state['mana']) == (
                        'Character level 5 · 538 XP', 'Health 4/36', 'Mana 0/21'), state
                    browser.click('css selector', '[data-action="80"]')
                    wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Restore mana')
                    rested = visible_state(browser)
                    assert (rested['clock'], rested['health'], rested['mana']) == (
                        'Clock 396000', 'Health 36/36', 'Mana 21/21'), rested
                    download, landing = walk_to_shade(browser)
                    assert (landing['progress'], landing['clock']) == (state['progress'], 'Clock 399068'), landing
                    return download, ('diagnostic-restart', landing)
                browser.command('WebDriver:ElementSendKeys', {
                    'id': browser.element('css selector', '#load-save'), 'text': str(path)})
                browser.click('css selector', '#load-character')
                wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Reload')
                wait_for(lambda: browser.script("return !document.querySelector('#viewport').hidden"), 'Render saved floor')
                message = browser.script("return document.querySelector('#message').textContent")
                assert message == f'Loaded {path.name}.', message
                if isinstance(expected, tuple) and expected[0] in ('diagnostic-restart', 'fresh-road5-restart'):
                    assert visible_state(browser) == expected[1]
                    print('PASS Firefox', expected[0], expected[1]['level'], expected[1]['clock'])
                    return
                if expected == 'fresh-road5':
                    for action, tick, message in [
                        (5, 4101, ''), (5, 4126, ''), (5, 4151, ''),
                        (42, 4201, 'You are interrupted!'), (42, 4251, 'You are interrupted!'),
                        (1, 4301, 'The Goblin laughs fiendishly at your futile attack.\nThe Goblin hits you!'),
                    ]:
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}' and
                                 browser.script("return !document.querySelector('#save-character').disabled"), 'Goblin pursuit')
                        state = opening_snapshot(browser)
                        assert state['message'].strip() == message, state
                    assert (state['position'], state['health']) == ('Column 16, row 48', 'Health 3/11'), state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('fresh-road5-restart', visible_state(browser))
                if expected in ('fresh-north4', 'fresh-stairs4', 'fresh-road4'):
                    clock = 3151
                    messages = {8: 'The Giant Red Ant bites you!'}
                    if expected == 'fresh-road4':
                        clock = 3701
                        actions = map(int, '1777777781221')
                        messages = {11: 'The Giant Bat bites you!'}
                    elif expected == 'fresh-stairs4':
                        actions = [8] * 9 + [2] + [1] * 12
                    else:
                        actions = [8] * 15 + [7]
                        messages[16] = 'The Evil Warrior hits you!\nKilled by an Evil Warrior'
                    for turn, action in enumerate(actions, 1):
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#new-character').disabled"),
                                 'Level 4 road')
                        state = opening_snapshot(browser)
                        clock += 50 if expected == 'fresh-road4' and turn == 9 else 25
                        assert state['clock'] == f'Clock {clock}', state
                        assert state['message'].strip() == messages.get(turn, ''), state
                    if expected != 'fresh-north4':
                        landing = ('Column 36, row 26', 'Health 5/11') if expected == 'fresh-stairs4' else (
                            'Column 30, row 20', 'Health 3/11')
                        assert (state['position'], state['health']) == landing, state
                        browser.click('css selector', '#save-character')
                        return browser.download(set()), visible_state(browser)
                    assert state['health'] == 'Health -4/11', state
                    print('PASS Firefox Level 4 road and Evil Warrior death')
                    return
                if expected == 'lit3':
                    state = visible_state(browser)
                    assert (state['level'], state['position'], state['clock']) == (
                        'Level 3', 'Column 22, row 9', 'Clock 2951'), state
                    print('PASS Firefox Level 3 lit landing')
                    return
                if expected == 'import-secret4':
                    state = visible_state(browser)
                    assert (state['level'], state['position'], state['clock'], state['health']) == (
                        'Level 4', 'Column 30, row 1', 'Clock 400308', 'Health 31/36'), state
                    print('PASS Firefox imported Level 4 secret door restart')
                    return
                if expected == 'import-east3':
                    trace = Path(__file__).with_name('fixtures') / 'import3-hobgoblin.json.gz'
                    for turn in json.loads(gzip.decompress(trace.read_bytes())):
                        browser.click('css selector', f'[data-action="{turn["action"]}"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'East passage')
                        state = opening_snapshot(browser)
                        assert (state['position'], state['clock'], state['health']) == (
                            f'Column {turn["x"]}, row {turn["y"]}', f'Clock {turn["clock"]}', f'Health {turn["health"]}/36'), state
                    browser.click('css selector', '[data-action="10"]')
                    wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Descend')
                    landing = visible_state(browser)
                    assert (landing['level'], landing['clock']) == ('Level 4', 'Clock 400308'), landing
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('diagnostic-restart', landing)
                if expected == 'import-south3':
                    for step in range(1, 8):
                        browser.click('css selector', '[data-action="5"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Move south')
                        after = visible_state(browser)
                        assert (after['position'], after['clock'], after['health'], after['mana']) == (
                            f'Column 6, row {17+step}', f'Clock {399068+26*step}', 'Health 36/36', 'Mana 21/21'), after
                    print('PASS Firefox recorded Level 3 import and seven south steps')
                    return
                def keys(sequence):
                    browser.command('WebDriver:PerformActions', {'actions': [{'type': 'key', 'id': 'keyboard',
                        'actions': [{'type': event, 'value': key} for key in sequence for event in ('keyDown', 'keyUp')]}]})
                if isinstance(expected, tuple) and expected[0] == 'helm-ascent':
                    _, level, sequence, end_tick, health, mana, max_health = expected
                    tick = int(visible_state(browser)['clock'].split()[1])
                    for action in sequence:
                        if action.isdigit() or action in 'nwldkef':
                            # Attacks take a full turn. The last westward hit earns level 7.
                            direction = {'n': '1', 'w': '7', 'l': '7', 'd': '5', 'k': '7', 'e': '3', 'f': '7'}.get(action, action)
                            browser.click('css selector', f'[data-action="{direction}"]')
                            if action == 'l':
                                wait_for(lambda: browser.script("return !!document.querySelector('.level-up-choice:enabled')"), 'Level 7')
                                browser.click('css selector', '[aria-label="Learn Heal Medium Wounds"]')
                            if action == 'k':
                                wait_for(lambda: browser.script("return !document.querySelector('#story').hidden"), 'Keep page 25')
                                text = browser.script("return document.querySelector('#story-text').textContent")
                                assert text.startswith('You return victoriously to town') and 'grandfather awaits' in text, text
                                browser.click('css selector', '#continue-story')
                            if action == 'f':
                                wait_for(lambda: browser.script("return !document.querySelector('#story').hidden"), 'Shade page 26')
                                text = browser.script("return document.querySelector('#story-text').textContent")
                                assert 'Welcome, my champion!' in text and 'The Helm is thine to keep' in text, text
                                assert 'motions for thee to take his place' in text, text
                                (folder / 'page26.txt').write_text(text)
                                browser.click('css selector', '#continue-story')
                            # The keep adds a queued east step to the first move.
                            tick += 50 if action in 'nwlde' else 25
                        else:
                            spell = {'p': 'Phase Door', 'r': 'Resist Acid', 'h': 'Heal Minor Wounds'}[action]
                            browser.click('css selector', f'[aria-label="Cast {spell}"]')
                            tick += 50
                        wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}' and
                                 browser.script("return !document.querySelector('#save-character').disabled"), f'Ascent {level} {tick}')
                    state = visible_state(browser)
                    assert state['level'].endswith(str(level)) and state['bag'].count('Helm of Storms') == 1, state
                    max_mana = 29 if max_health == 44 else 25
                    assert (state['health'], state['mana'], tick) == (
                        f'Health {health}/{max_health}', f'Mana {mana}/{max_mana}', end_tick), state
                    if level == 2 and max_health == 36:
                        assert state['progress'] == 'Character level 6 · 1243 XP', state
                    elif level == 2:
                        assert state['progress'] == 'Character level 7 · 1253 XP' and 'Heal Medium Wounds' in state['spells'], state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('helm626-reload', state)
                if isinstance(expected, tuple) and expected[0] == 'equip-mace3':
                    assert visible_state(browser) == expected[1]
                    browser.click('css selector', '[aria-label="Equip Mace"]')
                    wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Equip mace')
                    state = visible_state(browser)
                    assert state['clock'] == 'Clock 3351' and 'Weapon: Enchanted Mace' in state['equipment'], (
                        browser.script("return document.querySelector('#message').textContent"), state)
                    assert 'A Ring' in state['bag'] and 'Mace' not in state['bag']
                    browser.click('css selector', '#save-character')
                    equipped = browser.download(set())
                    raw = equipped.read_bytes()
                    # CASTLE2 1040:0bb6 after the native weapon transfer and 100 ticks.
                    offset = int.from_bytes(raw[12:14], 'little')
                    assert raw[offset+56:offset+64] == b'C2R1' + bytes.fromhex('249d1fd7')
                    return equipped, state
                if expected == 'ring-mace3':
                    for action in '35g5555555555g':
                        selector = '#get-items' if action == 'g' else f'[data-action="{action}"]'
                        browser.click('css selector', selector)
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), selector)
                    state = visible_state(browser)
                    message = browser.script("return document.querySelector('#message').textContent")
                    assert message == 'Mace' and 'A Ring' in state['bag'] and 'Mace' in state['bag'], (message, state)
                    assert (state['position'], state['clock'], state['health']) == ('Column 12, row 16', 'Clock 3251', 'Health 10/11')
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), state
                if expected in ('bolt9', 'thief9', 'far9'):
                    browser.click('css selector', '#character-stats summary')
                    assert browser.script("return Array.from(document.querySelectorAll('#attribute-values td'), c=>Number(c.textContent))") == [
                        53, 60, 60, 60, 60, 60, 42, 50]
                    assert browser.script("""return Array.from(document.querySelectorAll('#character-stats table:last-child td'),
                        cell=>cell.textContent.replace(/[^0-9()%a-z³]/gi,''))""") == [
                        'Easy', '290XP', '24', '2900(30000)g', '9150(1000000)cm³', '100%', '200%']
                    browser.click('css selector', '#character-stats summary')
                    def shoot(key, tick, mana, text):
                        browser.click('css selector', '[aria-label="Cast Cold Bolt"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#target-cursor').hidden"), 'Cold Bolt')
                        assert visible_state(browser)['mana'] == f'Mana {mana}/14'
                        assert browser.script("return document.querySelector('#save-character').disabled")
                        keys(key + '\ue007')
                        wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}' and
                                 browser.script("return !document.querySelector('#save-character').disabled"), text)
                        assert browser.script("return document.querySelector('#message').textContent") == text
                    def approach(route, clock):
                        for step, action in enumerate(route, 1):
                            browser.click('css selector', f'[data-action="{action}"]')
                            wait_for(lambda: visible_state(browser)['clock'] == f'Clock {clock + step * 25}', expected)
                    if expected == 'far9':
                        approach('5575566737', 47926)
                        hit = 'The Cold Bolt hit the Smirking Sneak Thief!'
                        west = '\ue012'
                        aim = west * 7 + '\ue015'
                        shoot(aim, 48226, 12, 'The Cold Bolt misses the Smirking Sneak Thief!')
                        shoot(aim, 48276, 10, hit)
                        shoot(west * 5, 48326, 8, hit)
                        shoot(west * 3, 48376, 6, hit)
                        shoot(west * 2, 48426, 4, hit + '\nThe Smirking Sneak Thief missed you!')
                        shoot(west, 48476, 2, hit + '\nThe Smirking Sneak Thief is dead!')
                        assert visible_state(browser)['progress'] == 'Character level 4 · 152 XP'
                        approach('7', 48476)
                        for tick in range(48551, 48802, 50):
                            browser.click('css selector', '[aria-label="Cast Resist Acid"]')
                            wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}', 'Restore mana')
                        approach('77777', 48801)
                        north = '\ue013'
                        ant = 'The Cold Bolt hit the Giant Red Ant!'
                        shoot(north * 3, 48976, 12, ant)
                        shoot(north * 2, 49026, 10, ant + '\nThe Giant Red Ant is dead!')
                        approach('1111', 49026)
                        wolf = 'The Cold Bolt hit the Gray Wolf!'
                        shoot(north * 2, 49176, 8, wolf)
                        shoot(north, 49226, 6, wolf + '\nThe Gray Wolf bites you!')
                        shoot(north, 49276, 4, wolf + '\nThe Gray Wolf attacks you 2 times and claws you 1 time!')
                        shoot(north, 49326, 2, wolf + '\nThe Gray Wolf is dead!')
                        approach('1', 49326)
                        assert visible_state(browser)['progress'] == 'Character level 4 · 170 XP'
                    elif expected == 'thief9':
                        approach('55755667777', 47926)
                        hit = 'The Cold Bolt hit the Smirking Sneak Thief!'
                        shoot('\ue012' * 4 + '\ue015', 48251, 12, hit)
                        shoot('\ue012' * 2, 48301, 10, hit + '\nThe Smirking Sneak Thief hits you!')
                        for tick, mana in ((48351, 8), (48401, 6)):
                            shoot('\ue012', tick, mana, hit + '\nYou feel a tug on your purse')
                        shoot('\ue012', 48451, 4, hit + '\nThe Smirking Sneak Thief is dead!')
                        assert visible_state(browser)['progress'] == 'Character level 4 · 152 XP'
                    else:
                        shoot('\ue013', 47976, 12, 'The Cold Bolt expodes in midair!')
                        shoot('\ue012', 48026, 10, 'The Cold Bolt hit the wall!')
                        approach('222133331211111112', 48026)
                        immune = 'The Cold Bolt hit the Spectre!\nThe Spectre is immune to the attack!\nThe Spectre hits you!'
                        shoot('\ue014\ue015', 48526, 8, immune)
                        shoot('\ue014\ue015', 48576, 6, immune)
                        assert visible_state(browser)['health'] == 'Health 15/34'
                    state = visible_state(browser)
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), state
                if isinstance(expected, tuple) and expected[0] == 'ogre-pile':
                    assert visible_state(browser) == expected[1]
                    return
                if expected == 'ogre-pursuit':
                    for direction, tick in zip((3, 5, 6, 7), (1701, 1726, 1751, 1776)):
                        browser.click('css selector', f'[data-action="{direction}"]')
                        wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}', 'Ogre pursuit')
                    state = visible_state(browser)
                    assert state['position'] == 'Column 1, row 15' and state['health'] == 'Health 19/36', state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('ogre-pile', state)
                if isinstance(expected, tuple) and expected[0] == 'ogre-reload':
                    assert visible_state(browser) == expected[1]
                    action = expected[2]
                    browser.click('css selector', f'[data-action="{action}"]')
                    wait_for(lambda: visible_state(browser)['clock'] == 'Clock 1701', 'Retreat from Ogre')
                    state = visible_state(browser)
                    assert state['position'] == f'Column 3, row {10 + action}' and state['health'] == expected[1]['health'], state
                    browser.click('css selector', '[data-action="3"]')
                    wait_for(lambda: visible_state(browser)['clock'] == 'Clock 1726', 'Move while Ogre waits')
                    state = visible_state(browser)
                    assert state['position'] == f'Column 4, row {10 + action}' and state['health'] == expected[1]['health'], state
                    browser.click('css selector', '[data-action="5"]')
                    wait_for(lambda: visible_state(browser)['clock'] == 'Clock 1751', 'Step south before next Ogre turn')
                    state = visible_state(browser)
                    assert state['position'] == f'Column 4, row {11 + action}' and state['health'] == expected[1]['health'], state
                    direction = 8 if action == 3 else 1
                    browser.click('css selector', f'[data-action="{direction}"]')
                    wait_for(lambda: visible_state(browser)['clock'] == 'Clock 1776', 'Ogre turn')
                    state = visible_state(browser)
                    if direction == 8:
                        assert state['health'] == 'Health 9/36' and state['position'] == 'Column 3, row 13', state
                        assert browser.script("return document.querySelector('#message').textContent") == 'The Huge Ogre hits you!'
                    else:
                        assert state['position'] == f'Column 4, row {10 + action}' and state['health'] == expected[1]['health'], state
                    return
                if isinstance(expected, tuple) and expected[0] == 'ogre':
                    _, spell, hp, cost, damage = expected
                    browser.click('css selector', f'button[aria-label="Cast {spell}"]')
                    wait_for(lambda: browser.script("return !document.querySelector('#cancel-target').disabled"), spell)
                    browser.command('WebDriver:PerformActions', {'actions': [{'type': 'key', 'id': 'keyboard',
                        'actions': [{'type': event, 'value': key} for key in ('\ue012', '\ue007') for event in ('keyDown', 'keyUp')]}]})
                    wait_for(lambda: visible_state(browser)['clock'] == 'Clock 1676', 'Ogre counterattack')
                    state = visible_state(browser)
                    assert state['health'] == f'Health {hp - damage}/36' and state['mana'] == f'Mana {21 - cost}/21', state
                    lines = [f'The {spell} hit the Huge Ogre!', f'You were hit by a {spell}!', 'The Huge Ogre hits you!']
                    if hp <= damage:
                        lines.append('Killed by a Huge Ogre')
                        assert browser.script("return document.querySelector('#save-character').disabled")
                    assert browser.script("return document.querySelector('#message').textContent").splitlines() == lines
                    if hp > damage:
                        browser.click('css selector', '#save-character')
                        return browser.download(set()), ('ogre-reload', state, {'Cold Ball': 2, 'Fireball': 3, 'Ball Lightning': 4}[spell])
                    return
                if expected in ('read-rune21', 'charged-rune21'):
                    reading = expected == 'read-rune21'
                    state = visible_state(browser)
                    assert state['level'] == 'Level 21' and state['clock'] == ('Clock 62269' if reading else 'Clock 62369'), state
                    if reading:
                        browser.click('css selector', '#get-items')
                        wait_for(lambda: browser.script("return !!document.querySelector('#bag .use-item:enabled')"), 'Take rune')
                        browser.click('css selector', '#bag .use-item')
                        tick, message = 62369, 'You feel the air charge around you...'
                    else:
                        browser.click('css selector', '[data-action="42"]')
                        tick, message = 62619, "You feel yourself yanked in a direction you didn't know existed!\nYou are interrupted!"
                    wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled") and
                             visible_state(browser)['clock'] == f'Clock {tick}', 'Rune of Return')
                    assert browser.script("return document.querySelector('#message').textContent") == message
                    state = visible_state(browser)
                    assert state['bag'] == 'Empty' and state['mana'] == 'Mana 4/5', state
                    if not reading:
                        assert (state['level'], state['position']) == ('Level 2', 'Column 12, row 24'), state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), 'charged-rune21' if reading else ('fall-reload', state)
                if expected in ('gold26', 'gold26-reload'):
                    pickup = expected == 'gold26'
                    def assert_coins(amount, ground):
                        assert browser.script("return document.querySelector('#ground').textContent") == ground
                        assert browser.script(f"return document.querySelector('#funds').textContent === 'Purse ' + ({amount}).toLocaleString() + ' · Bank 0 copper'")
                    before = visible_state(browser)
                    assert before['level'] == 'Level 26' and before['clock'] == 'Clock 40954', before
                    if pickup:
                        assert_coins(0, '44 pieces of Gold')
                    else:
                        assert_coins(4400, 'Empty')
                    browser.click('css selector', '#get-items')
                    wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Get coins')
                    message = browser.script("return document.querySelector('#message').textContent")
                    assert message == ('44 pieces of Gold' if pickup else 'Floor is Empty!'), message
                    assert_coins(4400, 'Empty')
                    assert visible_state(browser) == before
                    if pickup:
                        browser.click('css selector', '#save-character')
                        return browser.download(set()), 'gold26-reload'
                    return
                if returned_keep:
                    assert visible_state(browser) == expected
                    for action, tick, position in [(1, 1676, 'Column 27, row 22'), (4, 1701, 'Column 28, row 23')]:
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Leave keep')
                        state = visible_state(browser)
                        assert state['clock'] == f'Clock {tick}' and state['position'] == position, state
                        if action == 1:
                            assert browser.script("return document.querySelector('#message').textContent") == 'The gate is closed'
                    route = Path(__file__).resolve().parents[1] / 'evidence/ghidra/episode-2-level1-stair-route-oracle.json.gz'
                    steps = json.loads(gzip.decompress(route.read_bytes()))['steps']
                    back = [(int(key) + 3) % 8 + 1 for key in reversed(KEEP_APPROACH)]
                    for action in back + [step['action'] for step in steps] + [1]:
                        before = state['clock']
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Descend')
                        state = visible_state(browser)
                        assert state['clock'] != before, state
                    assert state['level'] == 'Level 2' and state['position'] == 'Column 12, row 24', state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), 'returned-arch'
                descents = {'snakes4': (5, 4876, 10), 'wraith5': (6, 8476, 5),
                            'armed6': (7, 12326, 11), 'armed7': (8, 13351, 6), 'pass8': (9, 17023, 11),
                            'pass9': (10, 24989, 1), 'bypass9': (10, 23302, 2),
                            'pass10': (11, 23376, 2), 'pass11': (12, 25599, 1), 'pass12': (13, 25673, 1),
                            'pass13': (14, 40769, 11), 'pass14': (15, 45644, 11), 'pass15': (16, 46844, 9), 'pass16': (17, 48619, 11), 'pass17': (18, 49044, 11), 'pass18': (19, 54069, 7), 'pass19': (20, 55919, 10), 'carryspell19': (20, 56569, 4), 'evadeblue20': (21, 57444, 5), 'northspell22': (23, 64894, 18), 'trapspell23': (24, 65005, 18), 'trapspell24': (25, 65560, 18), 'eastspell25': (26, 66337, 2), 'pass20': (21, 57219, 11)}
                continuation = isinstance(expected, tuple) and expected[0] in ('retreat4', 'north4', 'dragon-search4', 'statue4', 'snakes4', 'wraith5', 'thief5', 'hill-after13')
                fireball_scroll = expected == 'fireball21'
                if fireball_scroll:
                    expected = 'loot21'
                traces = ('east-bat3', 'rat3', 'star4', 'blue5', 'helmet5', 'armed6', 'armed7', 'armed8',
                          'gas8', 'pass8', 'armed9', 'hob9', 'dust9', 'pass9', 'bypass9', 'escape10', 'pass10', 'pass11', 'pass12', 'pass13', 'pass14', 'pass15', 'pass16', 'pass17', 'pass18', 'pass19', 'pass20', 'carryspell19', 'evadeblue20', 'northspell22', 'trapspell23', 'trapspell24', 'eastspell25', 'disarm21', 'bookpath19', 'lure20', 'cross21', 'loot21', 'north11', 'wraith11',
                          'armed10', 'stair10', 'rest10', 'pursuit10', 'giant13', 'glob13', 'dragon13', 'pursuit13', 'bear13', 'trail13', 'hill-wait13')
                if continuation or expected in ('shadow4', 'shelter4') or expected in traces:
                    fixtures = Path(__file__).with_name('fixtures')
                    if continuation:
                        assert visible_state(browser) == expected[1]
                        name = 'wolf-retreat4' if expected[0] == 'retreat4' else expected[0]
                        turns = json.loads(gzip.decompress((fixtures / f'shade-{name}.json.gz').read_bytes()))
                        if name == 'hill-after13':
                            expected = 'giant13'
                        if name == 'thief5':
                            approach = json.loads(gzip.decompress((fixtures / 'shade-wraith5.json.gz').read_bytes()))
                            turns = approach[:48] + turns
                    elif expected == 'disarm21':
                        turns = json.loads(gzip.decompress((fixtures / 'shade-diagtrap21.json.gz').read_bytes()))[:-1]
                    elif expected in traces:
                        turns = json.loads(gzip.decompress((fixtures / f'shade-{expected}.json.gz').read_bytes()))
                        if expected == 'hill-wait13':
                            approach = json.loads(gzip.decompress((fixtures / 'shade-giant13.json.gz').read_bytes()))
                            turns = approach[:-1] + turns
                    else:
                        name = 'shadow' if expected == 'shadow4' else 'wolf'
                        turns = json.loads(gzip.decompress((fixtures / f'shade-{name}-trapdoor4.json.gz').read_bytes()))
                        if expected == 'shelter4':
                            recovery = json.loads(gzip.decompress((fixtures / 'shade-wolf-recovery4.json.gz').read_bytes()))
                            turns = turns[:43] + recovery[:5]
                    second_level = expected in ('northspell22', 'trapspell23', 'trapspell24', 'eastspell25')
                    maximum_hp = 18 if second_level else 11
                    for turn in turns:
                        browser.click('css selector', f'[data-action="{turn["action"]}"]')
                        # The clock updates before the scene and combat messages finish rendering.
                        wait_for(lambda: browser.script("return !document.querySelector('#new-character').disabled") and
                                 visible_state(browser)["clock"] == f'Clock {turn["clock"]}', f'Step {turn["clock"]}')
                        state = visible_state(browser)
                        assert state['health'] == f'Health {turn["health"]}/{maximum_hp}', state
                        assert state['position'] == f'Column {turn["x"]}, row {turn["y"]}', state
                        if turn['messages']:
                            lines = browser.script("return document.querySelector('#message').textContent").splitlines()
                            assert lines[:len(turn['messages'])] == turn['messages'], lines
                        elif expected in ('carryspell19', 'evadeblue20', 'northspell22', 'trapspell23', 'trapspell24', 'eastspell25', 'disarm21', 'bookpath19', 'lure20', 'cross21'):
                            assert not browser.script("return document.querySelector('#message').textContent.trim()"), state
                        if fireball_scroll and turn['clock'] == 58794:
                            browser.click('css selector', '#get-items')
                            wait_for(lambda: browser.script("return !!document.querySelector('#bag .use-item:enabled')"), 'Take Fireball')
                    if expected == 'disarm21':
                        def step(action):
                            before = visible_state(browser)['clock']
                            browser.click('css selector', f'[data-action="{action}"]')
                            wait_for(lambda: visible_state(browser)['clock'] != before and
                                     browser.script("return !document.querySelector('#save-character').disabled"), str(action))

                        def disarm(tick):
                            browser.click('css selector', '#disarm')
                            keys('\ue007')
                            wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}', 'Disarm trap')

                        step(42)
                        disarm(59269)
                        wait_for(lambda: browser.script("return !!document.querySelector('.level-up-choice:enabled')"), 'Trap XP')
                        browser.click('css selector', '[aria-label="Learn Phase Door"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Phase Door')
                        for action in (4, 6, 6, 6, 6, 42):
                            step(action)
                        for tick in range(60594, 63595, 600):
                            disarm(tick)
                            wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Disarm turn')
                        state = visible_state(browser)
                        assert state['progress'] == 'Character level 2 · 14 XP' and state['health'] == 'Health 17/18', state
                        assert 'Phase Door' in state['spells'] and 'Sleep Monster' in state['spells'], state
                        browser.click('css selector', '#save-character')
                        return browser.download(set()), ('fall-reload', state)
                    if fireball_scroll:
                        browser.click('css selector', '#bag .use-item')
                        wait_for(lambda: browser.script("return !document.querySelector('#target-cursor').hidden"), 'Aim Fireball')
                        keys('lll\ue007')
                        wait_for(lambda: visible_state(browser)['clock'] == 'Clock 62369' and
                                 browser.script("return !document.querySelector('#save-character').disabled"), 'Fireball')
                        assert browser.script("return document.querySelector('#message').textContent") == 'The Fireball expodes in midair!'
                        state = visible_state(browser)
                        assert (state['health'], state['mana'], state['bag']) == ('Health 11/11', 'Mana 4/5', 'Empty'), state
                    if expected == 'bookpath19':
                        browser.click('css selector', '#get-items')
                        wait_for(lambda: browser.script("return !!document.querySelector('#bag .use-item:enabled')"), 'Take spellbook')
                        state = visible_state(browser)
                        assert 'A Book of Spells' in state['bag'] and state['health'] == 'Health 8/11', state
                    if expected in ('bookpath19', 'lure20', 'cross21', 'loot21', 'escape10', 'north11', 'wraith11', 'pursuit13', 'trail13', 'hill-wait13'):
                        if expected == 'wraith11':
                            assert state['mana'] == 'Mana 4/5', state
                        level = {'bookpath19': 19, 'lure20': 20, 'cross21': 21, 'loot21': 21, 'escape10': 10, 'north11': 11, 'wraith11': 11, 'pursuit13': 13, 'trail13': 13, 'hill-wait13': 13}[expected]
                        assert state['level'] == f'Level {level}', state
                        assert state['progress'] == 'Character level 1 · 8 XP', state
                        browser.click('css selector', '#save-character')
                        return browser.download(set()), ('hill-after13' if expected == 'hill-wait13' else 'fall-reload', state)
                    if expected in ('giant13', 'glob13', 'dragon13', 'bear13'):
                        killer = {'giant13': 'Hill Giant', 'glob13': 'Gelatinous Glob',
                                  'dragon13': 'Adult Green Dragon', 'bear13': 'Bear-Man'}[expected]
                        assert killer in lines[-1], lines
                        print('PASS Firefox Level 13', killer, 'attack')
                        return
                    if expected in ('armed10', 'stair10', 'rest10', 'pursuit10'):
                        assert 'Dust Elemental' in lines[-1], lines
                        print('PASS Firefox Level 10 Dust Elemental', expected)
                        return
                    if expected in ('armed9', 'hob9', 'dust9'):
                        killer = 'Dust Elemental' if expected == 'dust9' else 'Young Adult Green Dragon'
                        assert killer in lines[-1], lines
                        print('PASS Firefox Level 9 arrow trap and fatal attack by', killer)
                        return
                    if expected == 'gas8':
                        assert state['health'] == 'Health 1/11', state
                        browser.click('css selector', '#save-character')
                        return browser.download(set()), ('fall-reload', state)
                    if expected == 'armed8':
                        assert 'Gray Wolf' in lines[-1], lines
                        print('PASS Firefox Level 8 Gray Wolf on a trap')
                        return
                    if expected == 'blue5':
                        assert 'Young Blue Dragon' in lines[-1], lines
                        print('PASS Firefox Level 5 Young Blue Dragon counterattack')
                        return
                    if expected in ('star4', 'helmet5'):
                        if expected == 'star4':
                            item, equipped = 'Morning Star', 'Weapon: Normal Morning Star'
                            tick, health, stage = 3751, 11, 'snakes4'
                        else:
                            item, equipped = 'Leather Helmet', 'Helmet: Enchanted Leather Helmet'
                            tick, health, stage = 5176, 10, 'wraith5'
                        browser.click('css selector', '#get-items')
                        wait_for(lambda: item in visible_state(browser)['bag'], f'Pick up {item}')
                        browser.click('css selector', f'[aria-label="Equip {item}"]')
                        wait_for(lambda: equipped in visible_state(browser)['equipment'], f'Equip {item}')
                        state = visible_state(browser)
                        assert state['clock'] == f'Clock {tick}' and state['health'] == f'Health {health}/11', state
                        assert 'Weapon: Normal Morning Star' in state['equipment'], state
                        browser.click('css selector', '#save-character')
                        return browser.download(set()), (stage, state)
                    route = expected[0] if continuation else expected
                    if route == 'thief5':
                        assert state['health'] == 'Health 4/11', state
                        print('PASS Firefox Cave Bear and Smirking Sneak Thief damage')
                        return
                    if route in descents:
                        level, tick, hp = descents[route]
                        xp = 8 if route == 'bypass9' or level >= 11 else 6
                        progress = 'Character level 2 · 14 XP' if second_level else f'Character level 1 · {xp} XP'
                        assert state['progress'] == progress, state
                        browser.click('css selector', '[data-action="10"]')
                        wait_for(lambda: visible_state(browser)['level'] == f'Level {level}', f'Descend to Level {level}')
                        state = visible_state(browser)
                        assert (state['clock'], state['health']) == (f'Clock {tick}', f'Health {hp}/{maximum_hp}'), state
                        if second_level:
                            assert state['progress'] == progress and 'Phase Door' in state['spells'], state
                        if second_level or route in ('carryspell19', 'evadeblue20'):
                            assert 'Sleep Monster' in state['spells'], state
                        if level >= 6:
                            assert 'Helmet: Enchanted Leather Helmet' in state['equipment'], state
                        assert 'Weapon: Normal Morning Star' in state['equipment'], state
                        browser.click('css selector', '#save-character')
                        return browser.download(set()), ('fall-reload', state)
                    if expected == 'rat3':
                        assert 'Huge Lizard' in lines[-1], lines
                        print('PASS Firefox Level 3 Giant Rat kill and Huge Lizard attack')
                        return
                    if expected == 'east-bat3':
                        assert 'Giant Bat' in lines[-1], lines
                        print('PASS Firefox Level 3 Giant Bat melee and day rollover')
                        return
                    if continuation and expected[0] == 'statue4':
                        assert 'Animated Wooden Statue' in lines[-1], lines
                        print('PASS Firefox Level 4 statue miss, hit and fatal counterattack')
                        return
                    if continuation and expected[0] == 'dragon-search4':
                        assert 'Young Red Dragon' in lines[-1], lines
                        print('PASS Firefox Level 4 search interruption and fatal dragon attack')
                        return
                    if expected == 'shadow4':
                        assert lines[-1] == 'Killed by a Large Snake', lines
                        print('PASS Firefox Shadow melee and fatal snake attack')
                        return
                    browser.click('css selector', '#save-character')
                    next_stage = {'retreat4': 'north4', 'north4': 'dragon-search4'}[expected[0]] if continuation else 'retreat4'
                    return browser.download(set()), (next_stage, state)
                if expected in ('fall-west', 'fall-northwest', 'fresh-fall-west'):
                    action = 8 if expected == 'fall-northwest' else 7
                    browser.click('css selector', f'[data-action="{action}"]')
                    wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Fall to Level 4')
                    state = visible_state(browser)
                    tick = 2976 if expected == 'fresh-fall-west' else 5651
                    assert state['level'] == 'Level 4' and state['clock'] == f'Clock {tick}', state
                    assert 'You fall through a trap door!' in browser.script("return document.querySelector('#message').textContent")
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('fall-reload', state)
                if isinstance(expected, tuple) and expected[0] == 'fall-reload':
                    assert visible_state(browser) == expected[1]
                    print('PASS Firefox save restart', expected[1]['position'], expected[1]['health'])
                    return
                if isinstance(expected, tuple) and expected[0] == 'west-stair':
                    _, action, level, position, tick = expected
                    browser.click('css selector', f'[data-action="{action}"]')
                    wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'West stairs')
                    state = visible_state(browser)
                    assert (state['level'], state['position'], state['clock']) == (level, position, tick), state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('fall-reload', state)
                if expected == 'returned-arch':
                    browser.click('css selector', '[data-action="1"]')
                    wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Archway')
                    state = visible_state(browser)
                    assert state['level'] == 'Level 2' and state['position'] == 'Column 12, row 23', state
                    assert 'chill run down your spine' in browser.script("return document.querySelector('#message').textContent")
                    print('PASS Firefox sixth return, keep, seventh descent and Level 2 restart', state['clock'])
                    for action in [1]*18 + [7]*9 + [3]*9 + [5]*10 + [7]*3 + [1]:
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled || !document.querySelector('#story').hidden"), 'Shade route')
                        if browser.script("return !document.querySelector('#story').hidden"):
                            browser.click('css selector', '#continue-story')
                            wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Close story')
                    state = visible_state(browser)
                    assert state['clock'] == 'Clock 5576' and state['position'] == 'Column 9, row 14', state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), 'returned-stair'
                if expected == 'returned-stair':
                    browser.click('css selector', '[data-action="10"]')
                    wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Level 3')
                    state = visible_state(browser)
                    assert state['level'] == 'Level 3' and state['clock'] == 'Clock 5601', state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), state
                if isinstance(expected, dict) and expected.get('clock') == 'Clock 5601' and expected.get('level') == 'Level 3':
                    assert visible_state(browser) == expected
                    browser.click('css selector', '[data-action="9"]')
                    wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Return upstairs')
                    state = visible_state(browser)
                    assert (state['level'], state['position'], state['clock']) == ('Level 2', 'Column 9, row 15', 'Clock 5651'), state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('returned-up', expected['position'])
                if isinstance(expected, tuple) and expected[0] == 'returned-up':
                    for action, tick in [(1, 5676), (10, 5701)]:
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Revisit Level 3')
                        state = visible_state(browser)
                        assert state['clock'] == f'Clock {tick}', state
                    assert state['level'] == 'Level 3' and state['position'] == expected[1], state
                    print('PASS Firefox cached Level 2 and Level 3 round trip', state['position'], state['clock'])
                    return
                if expected == 'import-fall17':
                    state = visible_state(browser)
                    assert (state['level'], state['position'], state['clock']) == ('Level 17', 'Column 8, row 13', 'Clock 34053')
                    browser.click('css selector', '[data-action="2"]')
                    wait_for(lambda: browser.script("return !document.querySelector('#new-character').disabled"), "Trapdoor")
                    state = visible_state(browser)
                    message = browser.script("return document.querySelector('#message').textContent")
                    assert "You fall through a trap door!" in message, message
                    assert (state["level"], state["clock"]) == ("Level 20", "Clock 34090"), message
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), state
                if expected == 'rest20':
                    browser.click('css selector', '[data-action="59"]')
                    wait_for(lambda: browser.script("return document.activeElement.id === 'scene'"), 'Full health')
                    assert visible_state(browser)['clock'] == 'Clock 34090'
                    browser.click('css selector', '[data-action="80"]')
                    wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Mana rest')
                    state = visible_state(browser)
                    assert (state['clock'], state['mana']) == ('Clock 36290', 'Mana 2/9'), state
                    assert browser.script("return document.querySelector('#message').textContent").splitlines() == [
                        'You feel hardier!', 'You are interrupted!']
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), state
                if expected == 'rungnir':
                    return check_rungnir(browser)
                if expected == 'import-second22':
                    from check_episode_two_import_restart import SECOND_STAIR
                    for key in SECOND_STAIR:
                        before = visible_state(browser)['clock']
                        action = 42 if key == 'q' else key
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: visible_state(browser)['clock'] != before and
                                 browser.script("return !document.querySelector('#save-character').disabled"), f'Second stairs after {before}')
                    state = visible_state(browser)
                    assert (state['position'], state['clock']) == ('Column 53, row 27', 'Clock 45225')
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('import-cross23', state)
                if isinstance(expected, tuple) and expected[0] == 'import-cross23':
                    assert visible_state(browser) == expected[1]
                    for action, clock, hp in ((10, 45250, 17), (3, 45275, 9), (10, 45300, 9)):
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: visible_state(browser)['clock'] == f'Clock {clock}' and
                                 browser.script("return !document.querySelector('#save-character').disabled"), f'Stair route {clock}')
                        state = visible_state(browser)
                        assert state['health'] == f'Health {hp}/17', state
                    assert state['level'] == 'Level 24'
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('diagnostic-restart', state)
                if expected == 'import-ridge22':
                    for action in '92222333333434333333332222222':
                        before = visible_state(browser)['clock']
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: visible_state(browser)['clock'] != before and
                                 browser.script("return !document.querySelector('#save-character').disabled"), 'Approach ridge')
                    state = visible_state(browser)
                    assert (state['position'], state['clock']) == ('Column 46, row 7', 'Clock 38175')
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('import-horned22', state)
                if isinstance(expected, tuple) and expected[0] == 'import-horned22':
                    assert visible_state(browser) == expected[1]
                    browser.click('css selector', '[data-action="2"]')
                    wait_for(lambda: browser.script("return document.activeElement.id === 'new-character'"), 'Horned Devil')
                    assert opening_snapshot(browser)['message'].endswith('Killed by a Horned Devil')
                    assert visible_state(browser)['health'] == 'Health -7/17'
                    print('PASS Firefox imported ridge restart and Horned Devil combat')
                    return
                if expected == 'import-wait22':
                    assert visible_state(browser)['clock'] == 'Clock 37425'
                    for step in range(38):
                        action = 42 if step else 9
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: visible_state(browser)['clock'] == f'Clock {37450 + step * 600}' and
                                 browser.script("return !document.querySelector('#save-character').disabled"), 'Wait upstairs')
                    state = visible_state(browser)
                    assert state['level'] == 'Level 22'
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('import-wander23', state)
                if isinstance(expected, tuple) and expected[0] == 'import-wander23':
                    assert visible_state(browser) == expected[1]
                    for step, action in enumerate((10, 7, 7)):
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: visible_state(browser)['clock'] == f'Clock {59675 + step * 25}', 'Return to Level 23')
                    state = visible_state(browser)
                    assert (state['level'], state['position'], state['health']) == ('Level 23', 'Column 25, row 55', 'Health 17/17')
                    print('PASS Firefox imported Level 22 restart, delayed descent and two west steps')
                    return
                if expected == 'import-pursuit23':
                    return check_import_pursuit(browser)
                if isinstance(expected, tuple) and expected[0] == 'import-return23':
                    assert visible_state(browser) == expected[1]
                    return check_import_pursuit(browser, returning=True)
                if expected == 'fiend27':
                    state = visible_state(browser)
                    assert (state['level'], state['position'], state['clock']) == ('Level 27', 'Column 45, row 33', 'Clock 40751')
                    browser.click('css selector', '[data-action="2"]')
                    wait_for(lambda: browser.script("return document.activeElement.id === 'new-character'"), "Whirlwind")
                    message = browser.script("return document.querySelector('#message').textContent")
                    assert 'You missed the Abyss Fiend!' in message and 'Surtur summons a whirlwind around you!' in message, message
                    print('PASS Firefox Abyss Fiend and Surtur whirlwind', message)
                    return
                if expected in ('alt15', 'fall18', 'stairs18', 'stairs19', 'fall22', 'stairs23', 'safe23', 'east24', 'stairs25', 'east26', 'stairs26', 'door27', 'east27', 'dog5', 'trained6', 'cursed6', 'pool6', 'batfight6', 'brace6', 'trained7', 'trained8', 'trained9', 'trained10', 'wizard10', 'trained11', 'trained12', 'trained13', 'trainedFall13', 'wight16', 'trained17', 'trained18', 'trained19', 'trained20', 'trained21', 'trained22', 'trained23', 'trained24', 'trained25', 'trained26', 'heal24', 'healed25', 'healed26', 'healed27', 'west27', 'surtur27', 'throne27'):
                    if expected == 'brace6':
                        actions = (7, 8, 8)
                        level, tick = 'Level 6', 'Clock 8626'
                    elif expected in ('surtur27', 'throne27'):
                        actions = (3,) * 23 + (5,) + (6,) * 12 + (5,) * 4 + (4,) + (5,) * 9 + (3, 3)
                        actions += ('h', 42, 42, 3) if expected == 'throne27' else (42,)
                        level, tick = 'Level 27', 'Clock 40751' if expected == 'throne27' else 'Clock 40051'
                    elif expected == 'west27':
                        actions = (42, 42, 1, 1, 7, 7, 7, 7, 42, 7, 7, 1) + (7,) * 23
                        level, tick = 'Level 27', 'Clock 38126'
                    elif expected == 'healed27':
                        actions = (*map(int, '5555555555566667777777777667677878877776877777788881111111124322223'), 10)
                        level, tick = 'Level 27', 'Clock 35451'
                    elif expected == 'healed26':
                        actions = (6,) + (7,) * 47 + tuple(map(int, '667755555')) + (3,) * 18
                        actions += ('h', 3, 2, 2, 3, 4, 5, 5, 10)
                        level, tick = 'Level 26', 'Clock 33751'
                    elif expected == 'trained26':
                        actions = (2, 1, 1, 8, 1, 8, 10)
                        level, tick = 'Level 26', 'Clock 31751'
                    elif expected == 'heal24':
                        actions = ('h', *map(int, '18777777'))
                        level, tick = 'Level 24', 'Clock 31601'
                    elif expected in ('trained25', 'healed25'):
                        actions = (*map(int, '18777777'), 10)
                        if expected == 'healed25':
                            actions = ('h', *actions)
                        level, tick = 'Level 25', 'Clock 31626' if expected == 'healed25' else 'Clock 31576'
                    elif expected == 'trained24':
                        actions = (*STAIRS23, 10)
                        level, tick = 'Level 24', 'Clock 31351'
                    elif expected == 'trained23':
                        actions = (*map(int, STAIRS22), 10)
                        level, tick = 'Level 23', 'Clock 29826'
                    elif expected == 'trained22':
                        actions = (*map(int, STAIRS21), 10)
                        level, tick = 'Level 22', 'Clock 28651'
                    elif expected == 'trained21':
                        actions = (*map(int, STAIRS20), 10)
                        level, tick = 'Level 21', 'Clock 26501'
                    elif expected == 'trained20':
                        actions = (5, 2, 10)
                        level, tick = 'Level 20', 'Clock 24776'
                    elif expected == 'trained19':
                        actions = (*map(int, '333311118777'), 10)
                        level, tick = 'Level 19', 'Clock 24701'
                    elif expected == 'trained18':
                        actions = tuple(42 if c == 's' else int(c) for c in STAIRS17) + (10,)
                        level, tick = 'Level 18', 'Clock 24376'
                    elif expected == 'trained17':
                        actions = tuple(42 if c == 's' else c for c in '3737373h737777777777666662626262626262626s7888') + (10,)
                        level, tick = 'Level 17', 'Clock 20751'
                    elif expected == 'wight16':
                        actions = (42 if c == 's' else int(c) for c in '33322s3333335543333322322')
                        level, tick = 'Level 16', 'Clock 20251'
                    elif expected == 'trainedFall13':
                        actions = map(int, '5665555555465433334444343333333333333334666666')
                        level, tick = 'Level 16', 'Clock 18951'
                    elif expected == 'trained13':
                        actions = (1, 10)
                        level, tick = 'Level 13', 'Clock 17417'
                    elif expected == 'trained12':
                        actions = tuple(42 if c == 's' else int(c) for c in '55s43221111112111111811111187811888811111s11118') + (10,)
                        level, tick = 'Level 12', 'Clock 17343'
                    elif expected == 'trained11':
                        actions = tuple(map(int, '21111555555567677654333333334434')) + (10,)
                        level, tick = 'Level 11', 'Clock 13689'
                    elif expected == 'wizard10':
                        actions = '44455554433333hh3333444466655555555hh5555555556'
                        level, tick = 'Level 10', 'Clock 12476'
                    elif expected == 'trained10':
                        actions = tuple(map(int, '566677777777777777778111')) + (10,)
                        level, tick = 'Level 10', 'Clock 11126'
                    elif expected == 'trained9':
                        actions = tuple(map(int, '373737372233344333333333333288822222321111187777777776788')) + (10,)
                        level, tick = 'Level 9', 'Clock 10476'
                    elif expected == 'trained8':
                        actions = (2,) * 5 + (10,)
                        level, tick = 'Level 8', 'Clock 9026'
                    elif expected == 'trained7':
                        actions = (4, 4, 4, 4, 5, 5, 6, 6, 7, 10)
                        level, tick = 'Level 7', 'Clock 8876'
                    elif expected == 'pool6':
                        actions = (1,) * 5 + (3,) * 7
                        level, tick = 'Level 6', 'Clock 8151'
                    elif expected == 'batfight6':
                        actions = (1,) * 20 + (8, 8)
                        level, tick = 'Level 6', 'Clock 8451'
                    elif expected == 'cursed6':
                        actions = (1, 1, 1, 1, 8, 7, 7)
                        level, tick = 'Level 6', 'Clock 8126'
                    elif expected == 'trained6':
                        actions = (2, 1, 1, 1, 1, 1, 1, 1, 10)
                        level, tick = 'Level 6', 'Clock 7851'
                    elif expected == 'dog5':
                        actions = (1, 1, 1, 1, 3)
                        level, tick = 'Level 5', 'Clock 3376'
                    elif expected == 'east27':
                        actions = (2, 3, 4, 4, 4, 4, 42, 42, 3, 3, 3, 3, 5, 5, 5, 5, 5, 5)
                        level, tick = 'Level 27', 'Clock 32276'
                    elif expected == 'door27':
                        actions = (5, 5, 6, 5, 5, 5, 42)
                        level, tick = 'Level 27', 'Clock 31401'
                    elif expected == 'stairs26':
                        actions = map(int, '372333333333344433333444444543333333346677777777777768777777776')
                        level, tick = 'Level 26', 'Clock 30626'
                    elif expected == 'east26':
                        actions = map(int, '2333333333344433333444444543')
                        level, tick = 'Level 26', 'Clock 29726'
                    elif expected == 'stairs25':
                        actions = map(int, '88811118768')
                        level, tick = 'Level 25', 'Clock 28976'
                    elif expected == 'east24':
                        actions = (3,)
                        level, tick = 'Level 24', 'Clock 28676'
                    elif expected == 'safe23':
                        actions = map(int, '345544566667')
                        level, tick = 'Level 23', 'Clock 28626'
                    elif expected == 'stairs23':
                        actions = map(int, '44445566667')
                        level, tick = 'Level 23', 'Clock 28601'
                    elif expected == 'fall22':
                        actions = (6,) * 10
                        level, tick = 'Level 22', 'Clock 27926'
                    elif expected == 'stairs19':
                        actions = map(int, '24444')
                        level, tick = 'Level 19', 'Clock 27651'
                    elif expected == 'stairs18':
                        actions = map(int, '44445555118866655555')
                        level, tick = 'Level 18', 'Clock 27501'
                    elif expected == 'alt15':
                        actions = (*map(int, '3333333322233455555433333333333333333444'), 10)
                        level, tick = 'Level 15', 'Clock 26051'
                    else:
                        actions = map(int, '22222434443222222233333333333333211111')
                        level, tick = 'Level 18', 'Clock 27001'
                    for action in actions:
                        before = visible_state(browser)['clock']
                        selector = '[aria-label="Cast Heal Minor Wounds"]' if action == 'h' else f'[data-action="{action}"]'
                        browser.click('css selector', selector)
                        try:
                            wait_for(lambda: visible_state(browser)["clock"] != before and
                                     browser.script("return !document.querySelector('#save-character').disabled"), expected)
                        except TimeoutError as error:
                            raise AssertionError((before, browser.script("return document.querySelector('#message').textContent"))) from error
                    state = visible_state(browser)
                    hp = {"dog5": 2, "door27": 6, "east24": 10, "safe23": 10, "stairs23": 2, "fall22": 9}.get(expected, 11)
                    if expected == 'pool6':
                        assert (state['level'], state['clock'], state['health']) == (level, tick, 'Health 16/18'), state
                        assert browser.script("return document.querySelector('#message').textContent") == 'You fell into a pool of water!'
                    elif expected == 'batfight6':
                        assert (state['level'], state['clock'], state['health']) == (level, tick, 'Health 17/18'), state
                    elif expected in ('cursed6', 'brace6'):
                        browser.click('css selector', '#get-items')
                        wait_for(lambda: browser.script("return !!document.querySelector('#bag .equipment-action:enabled')"), 'Take armor')
                        browser.click('css selector', '#bag .equipment-action')
                        wait_for(lambda: visible_state(browser)['clock'] == tick and
                                 browser.script("return !document.querySelector('#save-character').disabled"), 'Wear armor')
                        state = visible_state(browser)
                        gear, hp = ('Bracers: Enchanted Bracers of Defense', 17) if expected == 'brace6' else ('Armor: Cursed Suit of Studded Leather Armor', 18)
                        assert gear in state['equipment'] and state['health'] == f'Health {hp}/18' and state['bag'] == 'Empty', state
                    elif expected in ('trained6', 'trained7', 'trained8', 'trained9', 'trained10', 'wizard10', 'trained11', 'trained12', 'trained13', 'trainedFall13', 'wight16', 'trained17', 'trained18', 'trained19', 'trained20', 'trained21', 'trained22', 'trained23', 'trained24', 'trained25', 'trained26', 'heal24', 'healed25', 'healed26', 'healed27', 'west27', 'surtur27', 'throne27'):
                        if expected in ('trained7', 'trained8', 'trained9', 'trained10', 'wizard10', 'trained11', 'trained12', 'trained13', 'trainedFall13', 'wight16', 'trained17', 'trained18', 'trained19', 'trained20', 'trained21', 'trained22', 'trained23', 'trained24', 'trained25', 'trained26', 'heal24', 'healed25', 'healed26', 'healed27', 'west27', 'surtur27', 'throne27'):
                            assert 'Enchanted Bracers of Defense' in state['equipment'], state
                        if expected == 'wight16':
                            assert (state['position'], state['health']) == ('Column 52, row 55', 'Health 8/16'), state
                        if expected == 'heal24':
                            assert (state['health'], state['mana']) == ('Health 18/18', 'Mana 1/9'), state
                        if expected == 'wizard10':
                            assert (state['position'], state['health'], state['mana']) == ('Column 31, row 53', 'Health 16/18', 'Mana 4/9'), state
                        # The live clock changes the landing and any immediate attacks.
                        assert (state["level"], state["clock"]) == (level, tick), state
                        assert state["health"].endswith("/16" if expected == 'wight16' else "/18") and "Enchanted War Hammer" in state["equipment"], state
                        assert "Heal Minor Wounds" in state["spells"], state
                    else:
                        assert (state["level"], state["clock"], state["health"]) == (level, tick, f"Health {hp}/11"), state
                    if expected in ('fall18', 'fall22', 'trainedFall13'):
                        assert browser.script("return document.querySelector('#message').textContent") == 'You fall through a trap door!'
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), state
                if expected == 'scroll23':
                    for step, key in enumerate('2188877777u7', 1):
                        selector = '#bag .use-item' if key == 'u' else f'[data-action="{key}"]'
                        browser.click('css selector', selector)
                        tick = 27926 + 25 * step + (25 if step >= 2 else 0) + (75 if step >= 11 else 0)
                        wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}' and
                                 browser.script("return !document.querySelector('#save-character').disabled"), f'Level 22 step {step}')
                    state = visible_state(browser)
                    assert (state['level'], state['health'], state['bag']) == ('Level 23', 'Health 10/11', 'Empty'), state
                    assert browser.script("return document.querySelector('#message').textContent") == 'You fall through a trap door!'
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), state
                if expected == 'east14':
                    tick = 17251
                    for step, action in enumerate([42] * 4 + [3] * 15, 1):
                        browser.click('css selector', f'[data-action="{action}"]')
                        tick += 600 if action == 42 else 50 if step == 17 else 25
                        wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}', 'Level 14 Search and fire glyph')
                        if step == 1:
                            assert browser.script("return document.querySelector('#message').textContent") == 'You find a trap!'
                    state = visible_state(browser)
                    assert state['position'] == 'Column 51, row 25' and state['health'] == 'Health 3/11', state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), state
                if expected in ('room14', 'west14'):
                    route = '667777777777777777776555545ss4643333333333333333'
                    if expected == 'west14':
                        route += '44677777777777777776555555567777777ss77777776'
                        doors, position, health = (25, 30, 86), 'Column 16, row 50', 'Health 11/11'
                    else:
                        route += '44444sssssss5445465555566555555s'
                        doors, position, health = (25, 30, 61), 'Column 53, row 61', 'Health 5/11'
                    tick = 20051
                    for step, key in enumerate(route, 1):
                        action = 42 if key == 's' else int(key)
                        browser.click('css selector', f'[data-action="{action}"]')
                        if key == 's':
                            tick += 100 if step == len(route) else 600
                        else:
                            tick += 50 if step in doors else 25
                        wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}', f'Level 14 step {step}')
                    state = visible_state(browser)
                    assert state['position'] == position and state['health'] == health, state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), state
                if expected in ('descend14', 'descend15', 'descend19', 'descend20', 'descend24', 'safe24', 'descend25', 'descend26', 'descend27'):
                    level, tick = {'descend14': (14, 17251), 'descend15': (15, 24776), 'descend19': (19, 27526), 'descend20': (20, 27676), 'descend24': (24, 28626), 'safe24': (24, 28651), 'descend25': (25, 28701), 'descend26': (26, 29001), 'descend27': (27, 30651)}[expected]
                    browser.click('css selector', '[data-action="10"]')
                    wait_for(lambda: browser.script("return !document.querySelector('#new-character').disabled"), f'Level {level} descent')
                    state = visible_state(browser)
                    assert state['level'] == f'Level {level}' and state['clock'] == f'Clock {tick}', (state, browser.script("return document.querySelector('#message').textContent"))
                    assert state['mana'] == 'Mana 3/5', state
                    assert (state['bag'] == 'Empty' if level >= 24 else 'Scroll' in state['bag']), state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), state
                if expected in ('secret13', 'stairs13'):
                    route = '566677777777777765555555555666687777777788888s777'
                    route += '7776421771515111' if expected == 'secret13' else '1' * 24 + '2345'
                    for step, key in enumerate(route, 1):
                        action = 42 if key == 's' else int(key)
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"),
                                 'Level 13 secret passage')
                        if action == 42:
                            assert browser.script("return document.querySelector('#message').textContent") == 'You find a secret door!'
                        tick = 14701 + 25 * step + (575 if step >= 46 else 0) + (25 if step >= 47 else 0)
                        assert visible_state(browser)['clock'] == f'Clock {tick}', step
                    state = visible_state(browser)
                    position = 'Column 4, row 34' if expected == 'secret13' else 'Column 11, row 14'
                    assert state['position'] == position and state['health'] == 'Health 2/11', state
                    if expected == 'stairs13':
                        assert state['mana'] == 'Mana 3/5' and 'Scroll' in state['bag'], state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), state
                if expected == 'west12':
                    for step, action in enumerate('4565465435656677773737737776', 1):
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"),
                                 'West passage')
                        state = visible_state(browser)
                        assert state['clock'] == f'Clock {13976 + 25 * step}', state
                    assert state['level'] == 'Level 12' and state['position'] == 'Column 32, row 52', state
                    assert state['health'] == 'Health 2/11', state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), state
                if expected in ('equip14', 'remove14'):
                    action, tick = ('Equip', 25001) if expected == 'equip14' else ('Unequip', 25051)
                    browser.click('css selector', f'[aria-label="{action} Suit of Rusty Armor"]')
                    wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}' and
                             browser.script("return !document.querySelector('#save-character').disabled"), action)
                    state = visible_state(browser)
                    assert ('Suit of Rusty Armor' in state['equipment']) == (action == 'Equip'), state
                    assert ('Suit of Rusty Armor' in state['bag']) == (action == 'Unequip'), state
                    assert 'Scroll' in state['bag'], state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), state
                if expected == 'summon26':
                    browser.click('css selector', '#bag .use-item')
                    wait_for(lambda: visible_state(browser)['clock'] == 'Clock 29176', expected)
                    state = visible_state(browser)
                    assert state['mana'] == 'Mana 1/5' and 'Staff' in state['bag'], state
                    assert browser.script("return document.querySelector('#message').textContent").splitlines() == [
                        'The Abyss Wraith touches you!', 'You lose  Mana', 'You resist the attack!']
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), state
                if expected in ('cold26', 'keyboard26', 'mouse26', 'cancel26', 'escape26', 'lethal26', 'resist26', 'direct26', 'kill26', 'indirect26', 'mutual26'):
                    browser.click('css selector', '#bag .use-item')
                    wait_for(lambda: browser.script("return !document.querySelector('#cancel-target').disabled"), expected)
                    if expected in ('cancel26', 'escape26'):
                        if expected == 'cancel26':
                            browser.click('css selector', '#cancel-target')
                        else:
                            browser.command('WebDriver:PerformActions', {'actions': [{'type': 'key', 'id': 'keyboard',
                                'actions': [{'type': 'keyDown', 'value': '\ue00c'}, {'type': 'keyUp', 'value': '\ue00c'}]}]})
                        text, tick = 'Command Aborted.', 29126
                    elif expected == 'keyboard26':
                        assert browser.script("return document.querySelector('#target-cursor:not([hidden])').textContent") == 'Column 4, row 21'
                        # Start at (4,21), stop at the left edge, then move northeast and south.
                        keys('\ue012' * 5 + '\ue00e' + '\ue015' + '\ue014' * 4)
                        marker, *bounds = browser.script("""
                            const marker=document.querySelector('#target-cursor'), tile=marker.getBoundingClientRect();
                            const map=document.querySelector('#scene').getBoundingClientRect();
                            return [marker.textContent, tile.left-map.left, tile.top-map.top, tile.width, tile.height];
                        """)
                        # Firefox can report a fractional pixel after subtracting viewport offsets.
                        assert marker == 'Column 5, row 21' and all(
                            abs(actual - expected_px) < 0.001
                            for actual, expected_px in zip(bounds, (160, 672, 32, 32), strict=True)), (marker, bounds)
                        before = visible_state(browser)
                        assert (before['position'], before['clock']) == ('Column 4, row 21', 'Clock 29126')
                        keys('\ue007')
                        text, tick = 'The Cold Ball expodes in midair!\nYou were hit by a Cold Ball!', 29226
                    else:
                        col, row = {'cold26': (10, 18), 'direct26': (21, 10), 'kill26': (21, 10),
                                    'indirect26': (21, 11), 'mutual26': (21, 11)}.get(expected, (5, 21))
                        x, y = browser.script(f"""
                            const c=document.querySelector('#scene'), v=document.querySelector('#viewport');
                            v.scrollTop={row}*32-100; v.scrollLeft={col}*32-100;
                            const r=c.getBoundingClientRect();
                            return [Math.floor(r.left+{col*32+16}*r.width/c.width), Math.floor(r.top+{row*32+16}*r.height/c.height)];
                        """)
                        browser.command('WebDriver:PerformActions', {'actions': [{
                            'type': 'pointer', 'id': 'mouse', 'parameters': {'pointerType': 'mouse'},
                            'actions': [{'type': 'pointerMove', 'x': x, 'y': y, 'duration': 0},
                                        {'type': 'pointerDown', 'button': 0}, {'type': 'pointerUp', 'button': 0}]}]})
                        if expected == 'lethal26':
                            wait_for(lambda: browser.script("return document.activeElement.id === 'new-character'"), 'Cold Ball death')
                            message = browser.script("return document.querySelector('#message').textContent")
                            assert message.splitlines() == ['The Cold Ball expodes in midair!', 'You were hit by a Cold Ball!', 'Killed by a spell'], message
                            print('PASS Firefox lethal Cold Ball')
                            return
                        text, tick = 'The Cold Ball expodes in midair!', 29226
                        if expected in ('kill26', 'indirect26', 'mutual26'):
                            wait_for(lambda: browser.script("return !!document.querySelector('.level-up-choice:enabled')"), expected)
                            assert browser.script("return document.querySelector('#save-character').disabled")
                            browser.click('css selector', '[aria-label="Learn Heal Minor Wounds"]')
                            text = 'You learn the spell of Heal Minor Wounds\nThe Gruesome Troll is dead!'
                            if expected != 'kill26':
                                text += '\nYou were hit by a Cold Ball!'
                            if expected == 'mutual26':
                                wait_for(lambda: browser.script("return document.activeElement.id === 'new-character'"), expected)
                                message = browser.script("return document.querySelector('#message').textContent")
                                assert message == text + '\nKilled by a spell', message
                                print('PASS Firefox lethal splash after learning')
                                return
                        if expected == 'direct26':
                            text = 'The Cold Ball hit the Gruesome Troll!\nThe Gruesome Troll hits you!'
                        if expected == 'mouse26':
                            text += '\nYou were hit by a Cold Ball!'
                        if expected == 'resist26':
                            text += '\nYou were hit by a Cold Ball!\nYou resist the attack!'
                    wait_for(lambda: browser.script("return document.querySelector('#message').textContent") == text, expected)
                    state = visible_state(browser)
                    assert state['clock'] == f'Clock {tick}' and state['bag'] == 'Empty', state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), state
                if expected in ('staff26', 'scroll26'):
                    route, name = ('334', 'Staff') if expected == 'staff26' else ('65555', 'Scroll')
                    for step, action in enumerate(route, 1):
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: visible_state(browser)['clock'] == f'Clock {29001 + step * 25}', expected)
                    browser.click('css selector', '#get-items')
                    wait_for(lambda: name in visible_state(browser)['bag'], expected)
                    state = visible_state(browser)
                    assert state['clock'] == f'Clock {29001 + len(route) * 25}', state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), state
                if expected == 'armor14':
                    for step, action in enumerate((9, 5, 5, 5, 5), 1):
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: visible_state(browser)['clock'] == f'Clock {24776 + step * 25}', 'Return to armor')
                    browser.click('css selector', '#get-items')
                    wait_for(lambda: 'Suit of Rusty Armor' in visible_state(browser)['bag'], 'Pick up armor')
                    state = visible_state(browser)
                    assert 'Scroll' in state['bag'] and state['clock'] == 'Clock 24901', state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), state
                if expected == "blue18":
                    for step, action in enumerate("444466666", 1):
                        browser.click("css selector", f'[data-action="{action}"]')
                        tick = 27001 + 25 * step + (25 if step == 9 else 0)
                        wait_for(lambda: visible_state(browser)["clock"] == f"Clock {tick}", "Blue dragon")
                    state = visible_state(browser)
                    assert state["health"] == "Health -3/11", state
                    assert browser.script("return document.querySelector('#save-character').disabled")
                    print("PASS Level 18 Very Old Blue Dragon", state)
                    return
                if expected in ('create15', 'create22'):
                    tick = 'Clock 28026' if expected == 'create22' else 'Clock 24876'
                    browser.click('css selector', '#bag .use-item')
                    wait_for(lambda: visible_state(browser)['clock'] == tick, 'Read Create Traps')
                    state = visible_state(browser)
                    if expected == 'create22':
                        assert 'Scroll' not in state['bag'] and state['health'] == 'Health 9/11', state
                        assert browser.script("return document.querySelector('#message').textContent") == 'You feel endangered!!'
                        browser.click('css selector', '#save-character')
                        return browser.download(set()), state
                    assert 'Scroll' not in state['bag'] and state['health'] == 'Health -3/11', state
                    assert browser.script("return document.querySelector('#save-character').disabled")
                    wait_for(lambda: browser.script("return !document.querySelector('#new-character').disabled"), 'Fatal scroll')
                    message = browser.script("return document.querySelector('#message').textContent")
                    assert message.splitlines()[-1] == 'Killed by an Old White Dragon', message
                    assert browser.script("return document.activeElement.id === 'new-character'")
                    print('PASS Level 15 fatal Create Traps', state)
                    return
                if expected in ('create13', 'resist13', 'resist15'):
                    landing = expected == 'resist15'
                    for tick in (() if landing else (14726, 14751, 14776)):
                        browser.click('css selector', '[data-action="5"]')
                        wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}' and
                                 browser.script("return !document.querySelector('#save-character').disabled"), 'South corridor')
                    if expected in ('resist13', 'resist15'):
                        for spell, tick in [('Fear', 24826 if landing else 14826), ('Acid', 24876 if landing else 14876)]:
                            browser.click('css selector', f'[aria-label="Cast Resist {spell}"]')
                            wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}' and
                                     browser.script("return !document.querySelector('#save-character').disabled"), spell)
                            assert browser.script("return document.querySelector('#message').textContent") == f'You feel more resistant to {spell}!'
                    else:
                        browser.click('css selector', '#bag .use-item')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Read scroll')
                    state = visible_state(browser)
                    assert state['level'] == ('Level 15' if landing else 'Level 13'), state
                    assert state['clock'] == ('Clock 24876' if landing else 'Clock 14876'), state
                    assert state['health'] == ('Health 11/11' if landing else 'Health 2/11'), state
                    if expected in ('resist13', 'resist15'):
                        assert state['mana'] == ('Mana 7/5' if landing else 'Mana 9/5') and 'Scroll' in state['bag'], state
                    else:
                        assert 'Scroll' not in state['bag'], state
                        assert browser.script("return document.querySelector('#message').textContent") == 'You feel endangered!!'
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), state
                if expected in ('south9', 'tile9'):
                    state = visible_state(browser)
                    position = 'Column 4, row 47' if expected == 'south9' else 'Column 1, row 55'
                    assert state['level'] == 'Level 9' and state['position'] == position, state
                    assert state['health'] == 'Health 11/11' and state['clock'] == 'Clock 10351', state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), state
                if expected == 'door9':
                    for step, action in enumerate('333333323333333333222117777777777777778', 1):
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"),
                                 'Level 9 Manticore passage')
                        state = visible_state(browser)
                        assert state['clock'] == f'Clock {11026 + 25 * step}', state
                        if step == 24:
                            assert browser.script("return document.querySelector('#message').textContent.trim()") == 'The Manticore bites you!'
                    assert state['position'] == 'Column 33, row 52' and state['health'] == 'Health 10/11', state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), state
                if expected == 'corridor9':
                    for step, action in enumerate('433333434333344333233333333', 1):
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"),
                                 'Level 9 corridor')
                        state = visible_state(browser)
                        assert state['clock'] == f'Clock {10351 + 25 * step}', state
                        assert state['health'] == 'Health 11/11', state
                        if step == 16:
                            assert browser.script("return document.querySelector('#message').textContent.trim()") == 'The Brown Bear missed you!'
                    assert state['position'] == 'Column 28, row 59' and state['level'] == 'Level 9', state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), state
                if expected == 'south8':
                    for action, tick in [(5, 10326), (10, 10351)]:
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#new-character').disabled"),
                                 'Level 9 descent')
                        state = visible_state(browser)
                        message = browser.script("return document.querySelector('#message').textContent")
                        assert state['clock'] == f'Clock {tick}', (state, message)
                        assert not browser.script("return document.querySelector('#save-character').disabled"), (state, message)
                    assert state['level'] == 'Level 9', state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), state
                if expected == 'heal-lizard5':
                    browser.click('css selector', '[aria-label="Cast Heal Minor Wounds"]')
                    wait_for(lambda: visible_state(browser)['clock'] == 'Clock 7626' and
                             browser.script("return !document.querySelector('#save-character').disabled"), 'Heal after level-up')
                    state = visible_state(browser)
                    assert (state['health'], state['mana']) == ('Health 18/18', 'Mana 8/9'), state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), state
                if expected in ('lizard5', 'phase5', 'shield5'):
                    assert visible_state(browser)["progress"] == "Character level 1 · 3 XP"
                    for action in [42] * 7 + [1] * 6:
                        before = visible_state(browser)['clock']
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: visible_state(browser)['clock'] != before and
                                 browser.script("return !document.querySelector('#save-character').disabled"), 'Level 5 recovery and combat')
                    tile = "return Array.from(document.querySelector('#scene').getContext('2d').getImageData(56*32,46*32,32,32).data)"
                    lizard = browser.script(tile)
                    browser.click('css selector', '[data-action="1"]')
                    spell = {'lizard5': 'Heal Minor Wounds', 'phase5': 'Phase Door', 'shield5': 'Shield'}[expected]
                    wait_for(lambda: browser.script("return !!document.querySelector('.level-up-choice:enabled')"), 'Level 2 spell choice')
                    assert visible_state(browser)["progress"] == "Character level 2 · 13 XP"
                    assert browser.script("return document.querySelector('#save-character').disabled")
                    browser.click('css selector', f'[aria-label="Learn {spell}"]')
                    wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), f'Learn {spell}')
                    state = visible_state(browser)
                    assert (state['health'], state['clock']) == ('Health 12/18', 'Clock 7576'), state
                    assert state["progress"] == "Character level 2 · 13 XP", state
                    assert spell in state['spells'] and browser.script(tile) != lizard
                    if expected != 'lizard5':
                        browser.click('css selector', f'[aria-label="Cast {spell}"]')
                        wait_for(lambda: visible_state(browser)['clock'] == 'Clock 7626' and
                                 browser.script("return !document.querySelector('#save-character').disabled"), f'Cast {spell}')
                        state = visible_state(browser)
                        position = 'Column 57, row 41' if expected == 'phase5' else 'Column 56, row 47'
                        assert (state['position'], state['mana'], state['health']) == (position, 'Mana 8/9', 'Health 12/18'), state
                        if expected == 'shield5':
                            assert browser.script("return document.querySelector('#message').textContent") == 'You feel protected!'
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), state
                if expected == "hammer5":
                    browser.click("css selector", "#free-hand .equipment-action")
                    wait_for(lambda: visible_state(browser)["clock"] == "Clock 3226" and
                             browser.script("return !document.querySelector('#save-character').disabled"), "Equip War Hammer")
                    state = visible_state(browser)
                    assert "Weapon: Enchanted War Hammer" in state["equipment"] and state["health"] == "Health 7/11", state
                    assert browser.script("return document.querySelector('#free-hand').textContent") == "Empty"
                    browser.click("css selector", "#save-character")
                    return browser.download(set()), state
                if expected == "fire27":
                    browser.click("css selector", '[data-action="6"]')
                    wait_for(lambda: visible_state(browser)["clock"] == "Clock 32301" and browser.script("return document.activeElement.id === 'new-character'"), "Level 27 Fire Elemental")
                    message = browser.script("return document.querySelector('#message').textContent")
                    assert message.splitlines() == ["The Fire Elemental burns you!", "Killed by a Fire Elemental"], message
                    return
                if expected == 'devil26':
                    for tick in (29751, 29776, 29826):
                        browser.click('css selector', '[data-action="3"]')
                        wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}', 'Level 26 corridor')
                        message = browser.script("return document.querySelector('#message').textContent")
                        if tick == 29776:
                            assert message == 'The Spiked Devil burns you!', message
                            assert visible_state(browser)['health'] == 'Health 3/11'
                    assert message.splitlines() == [
                        'You missed the Spiked Devil!', 'The Spiked Devil lashes you!',
                        'The Spiked Devil attacks you 2 times and claws you 1 time!', 'Killed by a Spiked Devil'], message
                    assert browser.script("return document.activeElement.id === 'new-character'")
                    print('PASS Level 26 Firefox Spiked Devil encounter')
                    return
                if expected == 'wand6':
                    browser.click('css selector', '[aria-label="Use Wand"]')
                    wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Detect Objects')
                    message = browser.script("return document.querySelector('#message').textContent")
                    assert message == 'You sense objects', message
                    state = visible_state(browser)
                    assert state['clock'] == 'Clock 5651', state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('wand6-restart', state)
                if isinstance(expected, tuple) and expected[0] == 'wand6-restart':
                    assert visible_state(browser) == expected[1]
                    browser.click('css selector', '#save-character')
                    for download in (path, browser.download(set())):
                        raw = download.read_bytes()
                        assert bytes.fromhex('03039a1000000000640222000000280000000000000069100000010000000000') in raw
                        offset = int.from_bytes(raw[12:14], 'little')
                        assert raw[offset+60:offset+64].hex() == 'bef8048b'
                    print('PASS Firefox Level 6 Detect Objects wand and charge persistence')
                    return
                if expected == 'potion6':
                    for action in (9, 5, 5, 5, 'get', 1, 1, 1, 10):
                        selector = '#get-items' if action == 'get' else f'[data-action="{action}"]'
                        browser.click('css selector', selector)
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), selector)
                    browser.click('css selector', '[aria-label="Use A Potion"]')
                    wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Levitation')
                    message = browser.script("return document.querySelector('#message').textContent")
                    assert message == 'You float into the air!', message
                    state = visible_state(browser)
                    assert (state['level'], state['clock'], state['health']) == ('Level 6', 'Clock 5851', 'Health 6/11')
                    assert 'Potion' not in state['bag']
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('potion6-restart', state)
                if isinstance(expected, tuple) and expected[0] == 'potion6-restart':
                    assert visible_state(browser) == expected[1]
                    browser.click('css selector', '#save-character')
                    for download in (path, browser.download(set())):
                        raw = download.read_bytes()
                        offset = int.from_bytes(raw[12:14], 'little')
                        assert raw[offset+60:offset+74].hex() == 'a1f208091e003e00ffff00000000'
                    print('PASS Firefox Level 5 pickup, Level 6 Levitation and effect persistence')
                    return
                if expected == 'warrior6':
                    for _ in range(4):
                        browser.click('css selector', '[data-action="5"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'South')
                    browser.click('css selector', '[data-action="5"]')
                    wait_for(lambda: browser.script("return document.activeElement.id === 'new-character'"), 'Evil Warrior')
                    message = browser.script("return document.querySelector('#message').textContent")
                    assert message.splitlines() == [
                        'You missed the Evil Warrior!', 'The Evil Warrior hits you!', 'Killed by an Evil Warrior'], message
                    print('PASS Firefox Level 6 Evil Warrior death')
                    return
                if expected == 'search11':
                    browser.click('css selector', '[data-action="42"]')
                    wait_for(lambda: visible_state(browser)['clock'] == 'Clock 26400', 'Search while slowed')
                    assert browser.script("return document.querySelector('#message').textContent") == 'You find a secret door!'
                    print('PASS Firefox Level 11 secret door search')
                    return
                if expected == 'escape21':
                    for row in (32, 22):
                        browser.click('css selector', '[aria-label="Cast Phase Door"]')
                        if row == 22:
                            browser.click('css selector', '#overdraw-confirmation button[value="yes"]')
                        wait_for(lambda: visible_state(browser)['position'].endswith(f'row {row}'), 'Phase Door')
                    for action in (1,) * 8 + (7,) * 5 + (10,):
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Level 22 stairs')
                    state = visible_state(browser)
                    assert (state['level'], state['health'], state['mana'], state['clock']) == (
                        'Level 22', 'Health 11/11', 'Mana -1/5', 'Clock 181675'), state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('escape22-restart', state)
                if isinstance(expected, tuple) and expected[0] == 'escape22-restart':
                    assert visible_state(browser) == expected[1]
                    print('PASS Firefox Phase Door overdraw and Level 22 restart')
                    return
                if expected == 'rest21':
                    browser.click('css selector', '[aria-label="Cast Phase Door"]')
                    wait_for(lambda: visible_state(browser)['position'] == 'Column 58, row 32', 'Escape Air Elemental')
                    for y in range(31, 27, -1):
                        browser.click('css selector', '[data-action="1"]')
                        wait_for(lambda: visible_state(browser)['position'] == f'Column 58, row {y}', 'North corridor')
                    browser.click('css selector', '[data-action="80"]')
                    wait_for(lambda: visible_state(browser)['clock'] == 'Clock 194625' and
                             browser.script("return !document.querySelector('#save-character').disabled"), 'Rest interruption')
                    assert browser.script("return document.querySelector('#message').textContent") == 'You are interrupted!'
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('rest21-restart', visible_state(browser))
                if isinstance(expected, tuple) and expected[0] == 'rest21-restart':
                    assert visible_state(browser) == expected[1]
                    print('PASS Firefox Level 21 rest interruption and restart')
                    return
                if expected in ('air21', 'red21'):
                    dragon = expected == 'red21'
                    actions = (1, 1, None, 1, 1) if dragon else (5,)
                    for action in actions:
                        selector = '[aria-label="Cast Phase Door"]' if action is None else f'[data-action="{action}"]'
                        browser.click('css selector', selector)
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled || document.activeElement.id==='new-character'"), 'Level 21 combat')
                    message = browser.script("return document.querySelector('#message').textContent")
                    expected_lines = [
                        'You missed the Very Old Red Dragon!', 'The Very Old Red Dragon lashes you!',
                        'The Very Old Red Dragon tramples you!', 'Killed by a Very Old Red Dragon'] if dragon else [
                        'The Air Elemental evades your swing!', 'The Air Elemental buffets you!',
                        'The Air Elemental buffets you!', 'Killed by an Air Elemental']
                    assert message.splitlines() == expected_lines, message
                    print('PASS Firefox', expected, expected_lines[-1])
                    return
                if expected == 'glyph20':
                    for tick in (120650, 120675):
                        browser.click('css selector', '[data-action="2"]')
                        wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}' and
                                 browser.script("return !document.querySelector('#save-character').disabled"), 'Approach glyph')
                    message = browser.script("return document.querySelector('#message').textContent")
                    assert message.splitlines() == [
                        'You trigger a hidden glyph!', 'You feel clumsier!', 'You lose  Dexterity'], message
                    state = visible_state(browser)
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('glyph20-restart', state)
                if isinstance(expected, tuple) and expected[0] == 'glyph20-restart':
                    assert visible_state(browser) == expected[1]
                    for x in range(32, 23, -1):
                        action = 8 if x == 32 else 7
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: visible_state(browser)['position'] == f'Column {x}, row 12', 'Escape west')
                    state = visible_state(browser)
                    assert (state['clock'], state['health']) == ('Clock 120900', 'Health 7/11'), state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('west20-restart', state)
                if isinstance(expected, tuple) and expected[0] == 'west20-restart':
                    assert visible_state(browser) == expected[1]
                    browser.click('css selector', '[data-action="42"]')
                    wait_for(lambda: visible_state(browser)['clock'] == 'Clock 121500' and
                             browser.script("return !document.querySelector('#save-character').disabled"), 'Search west')
                    assert browser.script("return document.querySelector('#message').textContent") == 'You find a secret door!'
                    browser.click('css selector', '[data-action="7"]')
                    wait_for(lambda: visible_state(browser)['clock'] == 'Clock 121550', 'Open west door')
                    state = visible_state(browser)
                    assert (state['position'], state['health']) == ('Column 23, row 12', 'Health 8/11'), state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('door20-restart', state)
                if isinstance(expected, tuple) and expected[0] == 'door20-restart':
                    assert visible_state(browser) == expected[1]
                    for action in (7, 7, 7, 80):
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Rest west')
                    state = visible_state(browser)
                    assert (state['clock'], state['health']) == ('Clock 179625', 'Health 11/11'), state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('mana20-restart', state)
                if isinstance(expected, tuple) and expected[0] == 'mana20-restart':
                    assert visible_state(browser) == expected[1]
                    for action in (3, None, 5, 5, 5, None, 3, 3, 3, 3, 42, 42, 3, 4, 10):
                        selector = '[aria-label="Cast Phase Door"]' if action is None else f'[data-action="{action}"]'
                        browser.click('css selector', selector)
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Level 21 stairs')
                    state = visible_state(browser)
                    assert (state['level'], state['clock'], state['health']) == ('Level 21', 'Clock 181225', 'Health 11/11'), state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('stairs21-restart', state)
                if isinstance(expected, tuple) and expected[0] == 'stairs21-restart':
                    assert visible_state(browser) == expected[1]
                    print('PASS Firefox Level 20 glyph, rest, secret doors and Level 21 restart')
                    return
                if expected == 'wake18':
                    for action, tick in zip((4, 3, 3, 3, None, 5, 10),
                                            (119750, 119800, 119825, 119850, 119900, 119925, 119950), strict=True):
                        selector = '[aria-label="Cast Phase Door"]' if action is None else f'[data-action="{action}"]'
                        browser.click('css selector', selector)
                        wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}', 'Level 18 dragon escape')
                    state = visible_state(browser)
                    assert (state['level'], state['health']) == ('Level 19', 'Health 11/11'), state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('wake19-restart', state)
                if isinstance(expected, tuple) and expected[0] == 'wake19-restart':
                    assert visible_state(browser) == expected[1]
                    print('PASS Firefox Level 18 wake check, Phase Door and Level 19 restart')
                    return
                if expected == 'stairs16':
                    for action in (None, 7, 7, 7, 5, 5, 42, 7, 7, 7, 7, 7, None, 3, 3, 3, 4, 4, 4, 10):
                        selector = '[aria-label="Cast Phase Door"]' if action is None else f'[data-action="{action}"]'
                        browser.click('css selector', selector)
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Level 17 stairs')
                    state = visible_state(browser)
                    assert (state['level'], state['clock'], state['health']) == ('Level 17', 'Clock 119150', 'Health 11/11'), state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('stairs17-restart', state)
                if isinstance(expected, tuple) and expected[0] == 'stairs17-restart':
                    assert visible_state(browser) == expected[1]
                    print('PASS Firefox Level 16 secret door, Level 17 descent and restart')
                    return
                if expected == "west16":
                    for x in range(35, 29, -1):
                        browser.click("css selector", '[data-action="7"]')
                        wait_for(lambda: visible_state(browser)["position"] == f"Column {x}, row 33", "West after Phase Door")
                    state = visible_state(browser)
                    assert (state["health"], state["clock"]) == ("Health 11/11", "Clock 118350"), state
                    browser.click("css selector", "#save-character")
                    return browser.download(set())
                if expected == 'phase16':
                    for x, y in ((33, 33), (38, 29), (33, 25), (36, 33)):
                        browser.click('css selector', '[aria-label="Cast Phase Door"]')
                        wait_for(lambda: visible_state(browser)['position'] == f'Column {x}, row {y}', 'Level 16 Phase Door')
                    state = visible_state(browser)
                    assert (state['health'], state['clock']) == ('Health 11/11', 'Clock 118200'), state
                    browser.click('css selector', '#save-character')
                    return browser.download(set())
                if expected == 'wander16':
                    for action in (3,) * 4 + (42,) * 3 + (5,) * 10 + (6,) * 3 + (7,) * 10:
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Level 16 corridor')
                    state = visible_state(browser)
                    assert (state['position'], state['clock']) == ('Column 41, row 27', 'Clock 118000'), state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('wander16-restart', state)
                if isinstance(expected, tuple) and expected[0] == 'wander16-restart':
                    assert visible_state(browser) == expected[1]
                    for tick in (118025, 118050, 118075, 118125):
                        browser.click('css selector', '[data-action="7"]')
                        wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}', 'Approach Ice Devil')
                    message = browser.script("return document.querySelector('#message').textContent")
                    assert message.splitlines() == [
                        'You missed the Ice Devil!', 'The Ice Devil bites you!', 'The Ice Devil lashes you!',
                        'The Ice Devil attacks you 2 times and claws you 1 time!', 'Killed by an Ice Devil'], message
                    print('PASS Firefox Level 16 Ice Devil wandering, restart and combat')
                    return
                if expected == 'bear15':
                    for action in (8,) + (7,) * 4 + (8,) + (7,) * 14 + (6, 7, 1):
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'West corridor')
                    state = visible_state(browser)
                    assert (state['position'], state['clock']) == ('Column 32, row 33', 'Clock 115450'), state
                    browser.click('css selector', '[data-action="10"]')
                    wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Level 16 stairs')
                    state = visible_state(browser)
                    assert (state['level'], state['clock']) == ('Level 16', 'Clock 115475'), state
                    message = browser.script("return document.querySelector('#message').textContent")
                    browser.click('css selector', '#save-character')
                    saved = browser.download(set())
                    assert 'recovery' not in message, (state, message, saved)
                    return saved, ('bear16-restart', state)
                if isinstance(expected, tuple) and expected[0] == 'bear16-restart':
                    assert visible_state(browser) == expected[1]
                    print('PASS Firefox Level 15 Cave Bear clock, Level 16 descent and restart')
                    return
                if expected in ('cold14', 'lightning19'):
                    action, tick, element, hp = (5, 114325, 'Cold', 7) if expected == 'cold14' else (1, 120300, 'Lightning', 6)
                    browser.click('css selector', f'[data-action="{action}"]')
                    wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}', f'Trigger {element} glyph')
                    message = browser.script("return document.querySelector('#message').textContent")
                    assert message.splitlines() == ['You trigger a hidden glyph!', f'You are hit by {element}!'], message
                    state = visible_state(browser)
                    assert state['health'] == f'Health {hp}/11'
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), (expected + '-restart', state)
                if isinstance(expected, tuple) and expected[0] == 'lightning19-restart':
                    assert visible_state(browser) == expected[1]
                    for action in (2,) * 4 + (1, 1) + (8,) * 4 + (7, 7, 10):
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Level 20 stairs')
                    state = visible_state(browser)
                    assert (state['level'], state['clock']) == ('Level 20', 'Clock 120625'), state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('lightning20-restart', state)
                if isinstance(expected, tuple) and expected[0] == 'lightning20-restart':
                    assert visible_state(browser) == expected[1]
                    print('PASS Firefox Level 19 lightning, pursuit and Level 20 restart')
                    return
                if isinstance(expected, tuple) and expected[0] == 'cold14-restart':
                    assert visible_state(browser) == expected[1]
                    for action in (4,) * 15 + (3, 3, 4, 6, 6, 10):
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Level 15 stairs')
                    state = visible_state(browser)
                    assert (state['level'], state['clock']) == ('Level 15', 'Clock 114850'), state
                    message = browser.script("return document.querySelector('#message').textContent")
                    browser.click('css selector', '#save-character')
                    saved = browser.download(set())
                    assert 'recovery' not in message, (state, message, saved)
                    return saved, ('cold15-restart', state)
                if isinstance(expected, tuple) and expected[0] == 'cold15-restart':
                    assert visible_state(browser) == expected[1]
                    print('PASS Firefox Level 14 cold glyph, Level 15 descent and both restarts')
                    return
                if expected == 'thief13':
                    for action in (1,) * 9 + (3,) + (2,) * 12:
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Level 13 corridor')
                    state = visible_state(browser)
                    assert (state['position'], state['clock']) == ('Column 39, row 14', 'Clock 114200'), state
                    browser.click('css selector', '[data-action="10"]')
                    wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Level 14 stairs')
                    state = visible_state(browser)
                    assert (state['level'], state['clock']) == ('Level 14', 'Clock 114225'), state
                    message = browser.script("return document.querySelector('#message').textContent")
                    browser.click('css selector', '#save-character')
                    saved = browser.download(set())
                    assert 'recovery' not in message, (state, message, saved)
                    return saved, ('thief14-restart', state)
                if isinstance(expected, tuple) and expected[0] == 'thief14-restart':
                    assert visible_state(browser) == expected[1]
                    print('PASS Firefox Level 13 distant thief, Level 14 descent and restart')
                    return
                if expected == 'phase26':
                    browser.click('css selector', '[aria-label="Cast Phase Door"]')
                    browser.click('css selector', '#overdraw-confirmation button[value="yes"]')
                    wait_for(lambda: visible_state(browser)['position'] == 'Column 26, row 18', 'Phase Door')
                    for action in [5]*3 + [7]*11 + [8]*2 + [7]*9:
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Level 26 passage')
                    state = visible_state(browser)
                    assert (state['position'], state['clock']) == ('Column 4, row 19', 'Clock 293950'), state
                    browser.click('css selector', '[data-action="10"]')
                    wait_for(lambda: visible_state(browser)['level'] == 'Level 27' and
                             browser.script("return !document.querySelector('#save-character').disabled"), 'Level 27 landing')
                    state = visible_state(browser)
                    assert (state['clock'], state['health'], state['mana']) == ('Clock 293975', 'Health 9/10', 'Mana -5/5'), state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('phase26-restart', state)
                if isinstance(expected, tuple) and expected[0] == 'phase26-restart':
                    assert visible_state(browser) == expected[1]
                    print('PASS Firefox Level 26 Phase Door, Level 27 descent and restart', expected[1]['position'])
                    return
                if expected == 'entry25':
                    state = visible_state(browser)
                    assert (state['level'], state['position'], state['clock']) == (
                        'Level 25', 'Column 49, row 30', 'Clock 293075'), state
                    for action in [2]*3 + [3]*4 + [10]:
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Level 26 stairs')
                    state = visible_state(browser)
                    assert (state['level'], state['clock'], state['health']) == ('Level 26', 'Clock 293275', 'Health 8/10'), state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('entry26-restart', state)
                if isinstance(expected, tuple) and expected[0] == 'entry26-restart':
                    assert visible_state(browser) == expected[1]
                    print('PASS Firefox Level 25 terrain 31 reload, Level 26 descent and restart')
                    return
                if isinstance(expected, tuple) and expected[0] == 'fiend26-restart':
                    assert visible_state(browser) == expected[1]
                    browser.click('css selector', '[data-action="1"]')
                    wait_for(lambda: visible_state(browser)['clock'] == 'Clock 47775', 'Abyss Fiend attack')
                    message = browser.script("return document.querySelector('#message').textContent")
                    assert message.splitlines() == ['You missed the Abyss Fiend!', 'The Abyss Fiend hits you!',
                                                    'The Abyss Fiend hits you!', 'Killed by an Abyss Fiend'], message
                    print('PASS Firefox Level 26 imported room, restart and fatal Abyss Fiend encounter')
                    return
                if expected in ('import-stairs24', 'import-stairs25', 'import-fiend26'):
                    level = int(expected[-2:])
                    name = 'import26-fiend.json.gz' if level == 26 else f'import{level}-stairs.json.gz'
                    trace = Path(__file__).with_name('fixtures') / name
                    for turn in json.loads(gzip.decompress(trace.read_bytes())):
                        if turn['health'] <= 0:
                            browser.click('css selector', '#save-character')
                            return browser.download(set()), ('fiend26-restart', state)
                        browser.click('css selector', f'[data-action="{turn["action"]}"]')
                        wait_for(lambda: visible_state(browser)['clock'] == f'Clock {turn["clock"]}' and
                                 browser.script("return !document.querySelector('#save-character').disabled"), f'Step {turn["clock"]}')
                        state = visible_state(browser)
                        assert state['health'] == f'Health {turn["health"]}/17', state
                        if turn['action'] != 10:  # Live time selects the next layout.
                            assert state['position'] == f'Column {turn["x"]}, row {turn["y"]}', state
                    assert state['level'] == f'Level {level + 1}'
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('diagnostic-restart', state)
                if expected == 'import-gas24':
                    browser.click('css selector', '[data-action="1"]')
                    wait_for(lambda: browser.script("return document.activeElement.id === 'new-character'"), 'Ice Devil during sleep')
                    state = visible_state(browser)
                    assert (state['clock'], state['health']) == ('Clock 45925', 'Health -5/17'), state
                    assert opening_snapshot(browser)['message'].splitlines() == [
                        'A cloud of gas surrounds you!', 'You fall asleep!', 'The Ice Devil freezes you!', 'Killed by an Ice Devil']
                    print('PASS Firefox imported Level 24 lethal sleep gas')
                    return
                if expected == 'gas24':
                    browser.click('css selector', '[data-action="1"]')
                    wait_for(lambda: visible_state(browser)['clock'] == 'Clock 291500', 'Sleep trap')
                    state = visible_state(browser)
                    assert (state['position'], state['health']) == ('Column 56, row 43', 'Health 5/10'), state
                    message = browser.script("return document.querySelector('#message').textContent")
                    assert message.splitlines() == ['A cloud of gas surrounds you!', 'You fall asleep!'], message
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('gas24-restart', state)
                if expected == 'west24':
                    for action in [2]*3 + [3] + [1]*13 + [7]*9 + [8, 42, 42] + [7]*8 + [5, 5]:
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Level 24 west passage')
                    state = visible_state(browser)
                    assert (state['position'], state['clock']) == ('Column 7, row 16', 'Clock 293050'), state
                    browser.click('css selector', '[data-action="10"]')
                    wait_for(lambda: visible_state(browser)['level'] == 'Level 25' and
                             browser.script("return !document.querySelector('#save-character').disabled"), 'Level 25 landing')
                    state = visible_state(browser)
                    assert (state['clock'], state['health'], state['mana']) == ('Clock 293075', 'Health 8/10', 'Mana -4/5'), state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('west24-restart', state)
                if isinstance(expected, tuple) and expected[0] in ('gas24-restart', 'west24-restart'):
                    assert visible_state(browser) == expected[1]
                    print('PASS Firefox', expected[0], expected[1]['level'], expected[1]['position'])
                    return
                if expected == 'east23':
                    for action in [1]*5 + [3, 3, 4] + [3]*12 + [1] + [8]*7 + [1]*4:
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Level 23 passage')
                    state = visible_state(browser)
                    assert (state['position'], state['clock'], state['health']) == ('Column 31, row 41', 'Clock 290000', 'Health 3/10'), state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('east23-restart', state)
                if isinstance(expected, tuple) and expected[0] == 'east23-restart':
                    assert visible_state(browser) == expected[1]
                    for action in [8]*3 + [1]*5:
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Dragon approach')
                    browser.click('css selector', '[aria-label="Cast Phase Door"]')
                    browser.click('css selector', '#overdraw-confirmation button[value="yes"]')
                    wait_for(lambda: visible_state(browser)['position'] == 'Column 20, row 23', 'Phase Door')
                    for _ in range(8):
                        browser.click('css selector', '[data-action="8"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Northwest passage')
                    state = visible_state(browser)
                    assert (state['position'], state['clock'], state['health'], state['mana']) == (
                        'Column 12, row 15', 'Clock 290450', 'Health 4/10', 'Mana -4/5'), state
                    for action in [8]*5 + [1, 1, 7, 7] + [5]*6:
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Level 24 stairs')
                    state = visible_state(browser)
                    assert (state['position'], state['clock']) == ('Column 5, row 14', 'Clock 290850'), state
                    # The published game samples the local clock when generating the landing.
                    browser.click('css selector', '[data-action="10"]')
                    wait_for(lambda: visible_state(browser)['level'] == 'Level 24' and
                             browser.script("return !document.querySelector('#save-character').disabled"), 'Level 24 landing')
                    state = visible_state(browser)
                    assert (state['clock'], state['health'], state['mana']) == ('Clock 290875', 'Health 4/10', 'Mana -4/5'), state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('landing24-restart', state)
                if isinstance(expected, tuple) and expected[0] == 'landing24-restart':
                    assert visible_state(browser) == expected[1]
                    print('PASS Firefox Level 23 east passage, Phase Door, Level 24 descent and restart')
                    return
                if expected == 'rest23':
                    browser.click('css selector', '[data-action="80"]')
                    wait_for(lambda: visible_state(browser)['clock'] == 'Clock 299550' and
                             browser.script("return !document.querySelector('#save-character').disabled"), 'Fiend interruption')
                    state = visible_state(browser)
                    assert (state['health'], state['mana']) == ('Health 10/10', 'Mana -3/5'), state
                    assert browser.script("return document.querySelector('#message').textContent") == 'You are interrupted!'
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('rest23-restart', state)
                if isinstance(expected, tuple) and expected[0] == 'rest23-restart':
                    assert visible_state(browser) == expected[1]
                    browser.click('css selector', '[data-action="1"]')
                    wait_for(lambda: visible_state(browser)['clock'] == 'Clock 299575' and
                             browser.script("return !document.querySelector('#save-character').disabled"), 'Fiend attacks')
                    assert visible_state(browser)['health'] == 'Health 1/10'
                    message = browser.script("return document.querySelector('#message').textContent")
                    assert message.splitlines() == ['The Abyss Fiend hits you!'] * 2, message
                    print('PASS Firefox Level 23 rest, restart and Abyss Fiend attacks')
                    return
                if expected == 'debt22':
                    assert visible_state(browser)['mana'] == 'Mana -1/5'
                    browser.click('css selector', '[data-action="80"]')
                    wait_for(lambda: visible_state(browser)['mana'] == 'Mana 5/5' and
                             browser.script("return !document.querySelector('#save-character').disabled"), 'Recover mana debt')
                    state = visible_state(browser)
                    assert (state['clock'], state['health']) == ('Clock 288475', 'Health 11/11'), state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('debt22-restart', state)
                if isinstance(expected, tuple) and expected[0] in ('debt22-restart', 'escape22'):
                    assert visible_state(browser) == expected[1]
                    for mana in range(4, -1, -1):
                        browser.click('css selector', '[aria-label="Cast Phase Door"]')
                        wait_for(lambda: visible_state(browser)['mana'] == f'Mana {mana}/5', 'Level 22 Phase Door')
                    def move(action):
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Level 22 corridor')
                    move(7)
                    move(2)
                    if expected[0] == 'escape22':
                        for mana in (-1, -2, -3):
                            browser.click('css selector', '[aria-label="Cast Phase Door"]')
                            browser.click('css selector', '#overdraw-confirmation button[value="yes"]')
                            wait_for(lambda: visible_state(browser)['mana'] == f'Mana {mana}/5', 'Confirm Phase Door')
                        for action in (2, 2) + (8,) * 8 + (10,):
                            move(action)
                        state = visible_state(browser)
                        assert (state['level'], state['clock'], state['health'], state['mana']) == (
                            'Level 23', 'Clock 289200', 'Health 6/10', 'Mana -3/5'), state
                        browser.click('css selector', '#save-character')
                        return browser.download(set()), ('stairs23-restart', state)
                    for _ in range(4):
                        move(2)
                    state = visible_state(browser)
                    assert (state['clock'], state['mana'], state['position']) == (
                        'Clock 288900', 'Mana -2/5', 'Column 20, row 35'), state
                    message = browser.script("return document.querySelector('#message').textContent")
                    assert message.splitlines() == [
                        'The Pale Wraith ignores your feeble flailings.', 'The Pale Wraith touches you!',
                        'You lose  Mana', 'You resist the attack!'], message
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('wraith22-restart', state)
                if isinstance(expected, tuple) and expected[0] == 'stairs23-restart':
                    assert visible_state(browser) == expected[1]
                    print('PASS Firefox Pale Wraith escape, acid spray and Level 23 restart')
                    return
                if isinstance(expected, tuple) and expected[0] == 'wraith22-restart':
                    assert visible_state(browser) == expected[1]
                    print('PASS Firefox Level 22 mana recovery, Wraith drain and both restarts')
                    return
                if expected == 'rest11':
                    browser.click('css selector', '[data-action="80"]')
                    wait_for(lambda: visible_state(browser)['clock'] == 'Clock 108600', 'Recover mana while slowed')
                    message = browser.script("return document.querySelector('#message').textContent")
                    assert message.splitlines() == ['You feel faster'] * 2, message
                    state = visible_state(browser)
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('rest11-restart', state)
                if isinstance(expected, tuple) and expected[0] == 'rest11-restart':
                    assert visible_state(browser) == expected[1]
                    print('PASS Firefox Level 11 mana rest, both slow expiries and restart')
                    return
                if expected == 'slow11':
                    browser.click('css selector', '[data-action="7"]')
                    wait_for(lambda: visible_state(browser)['clock'] == 'Clock 24250', 'Trigger slowing glyph')
                    message = browser.script("return document.querySelector('#message').textContent")
                    assert message.splitlines() == ['You trigger a hidden glyph!', 'You feel slower'], message
                    state = visible_state(browser)
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('slow11-restart', state)
                if isinstance(expected, tuple) and expected[0] == 'slow11-restart':
                    assert visible_state(browser) == expected[1]
                    browser.click('css selector', '[data-action="3"]')
                    wait_for(lambda: visible_state(browser)['clock'] == 'Clock 24300', 'Move under both slow effects')
                    assert visible_state(browser)['position'] == 'Column 31, row 8'
                    print('PASS Firefox Level 11 slowing glyph after gas and restart')
                    return
                if expected == 'slow9':
                    browser.click('css selector', '[data-action="8"]')
                    wait_for(lambda: visible_state(browser)['clock'] == 'Clock 21388', 'Trigger slowing gas')
                    message = browser.script("return document.querySelector('#message').textContent")
                    assert message.splitlines() == ['A cloud of gas surrounds you!', 'You feel slower'], message
                    state = visible_state(browser)
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('slow9-restart', state)
                if isinstance(expected, tuple) and expected[0] == 'slow9-restart':
                    assert visible_state(browser) == expected[1]
                    browser.click('css selector', '[data-action="3"]')
                    wait_for(lambda: visible_state(browser)['clock'] == 'Clock 21425', 'Move while slowed')
                    assert visible_state(browser)['position'] == 'Column 23, row 41'
                    for action in (3,) * 5 + (1,) * 5 + (8,) + (1,) * 16 + (10,):
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Level 10 stairs')
                    state = visible_state(browser)
                    assert (state['level'], state['clock'], state['health']) == ('Level 10', 'Clock 22461', 'Health 11/11'), state
                    message = browser.script("return document.querySelector('#message').textContent")
                    browser.click('css selector', '#save-character')
                    saved = browser.download(set())
                    assert 'recovery' not in message, (state, message, saved)
                    return saved, ('slow10-restart', state)
                if isinstance(expected, tuple) and expected[0] == 'slow10-restart':
                    assert visible_state(browser) == expected[1]
                    print('PASS Firefox Level 9 slowing gas, Level 10 descent and both restarts')
                    return
                if expected in ('shield526', 'cross527', 'sleep526', 'lure527', 'gates527'):
                    if expected == 'gates527':
                        browser.click('css selector', '[aria-label="Cast Magic Arrow"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#target-cursor').hidden"), 'Aim at Surtur')
                        keys('yy\ue007')
                        wait_for(lambda: browser.script("return !document.querySelector('#story').hidden"), 'Surtur introduction')
                        assert browser.script("return document.querySelector('#story-text').textContent").startswith('As you attack Surtur')
                        browser.click('css selector', '#continue-story')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Close story')
                        tick, level, mana = 126545, 27, 20
                        actions = [4] * 3 + [5] * 5 + [7] * 13 + ['Phase Door'] + ['Resist Acid'] * 7
                    elif expected == 'lure527':
                        tick, level, mana = 126045, 27, 8
                        actions = ['Phase Door'] * 2 + [8, 2, 6, 5] + ['Heal Minor Wounds'] * 2 + ['Phase Door'] + ['Heal Minor Wounds'] * 2
                    elif expected == 'shield526':
                        tick, level, mana = 124045, 26, 11
                        actions = ['Shield'] + ['Resist Acid'] * 3 + ['Phase Door'] * 12 + [6, 5, 6, 7, 10]
                    else:
                        tick = 124970
                        actions = ['Resist Acid'] * 9 + ['Phase Door'] * 5
                        if expected == 'sleep526':
                            level, mana = 26, 19
                            actions.append('Sleep Monster')
                        else:
                            level, mana = 27, 15
                            actions += [2, 1, 1, 8, 10] + ['Heal Minor Wounds'] * 5
                    for action in actions:
                        if isinstance(action, str):
                            browser.click('css selector', f'[aria-label="Cast {action}"]')
                            if action == 'Sleep Monster':
                                wait_for(lambda: browser.script("return !document.querySelector('#target-cursor').hidden"), 'Aim at Bear-Man')
                                keys('k\ue007')
                            tick += 50
                        else:
                            browser.click('css selector', f'[data-action="{action}"]')
                            tick += 25
                        wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}' and
                                 browser.script("return !document.querySelector('#save-character').disabled"), str(action))
                        if expected == 'gates527' and tick == 126595:
                            assert 'Surtur opens a gate!' in browser.script("return document.querySelector('#message').textContent")
                        if expected == 'lure527' and action == 2:
                            assert 'Surtur summons a whirlwind' in browser.script("return document.querySelector('#message').textContent")
                            assert visible_state(browser)['health'] == 'Health 9/35'
                    if expected == 'gates527':
                        assert visible_state(browser)['position'] == 'Column 20, row 34'
                    if expected == 'sleep526':
                        assert 'You see the Bear-Man fall asleep!' in browser.script("return document.querySelector('#message').textContent")
                    state = visible_state(browser)
                    assert (state['level'], state['health'], state['mana']) == (f'Level {level}', 'Health 35/35', f'Mana {mana}/21'), state
                    assert state['progress'] == 'Character level 5 · 291 XP', state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), (expected + '-reload', state)
                if expected == 'gas527':
                    def trap_action_complete(tick):
                        return (visible_state(browser)['clock'] == f'Clock {tick}' and
                                browser.script("return !document.querySelector('#save-character').disabled"))

                    browser.click('css selector', '[data-action="42"]')
                    wait_for(lambda: trap_action_complete(130320), 'Search east')
                    assert 'You find a trap!' in browser.script("return document.querySelector('#message').textContent")
                    for tick in (130920, 131520):
                        browser.click('css selector', '#disarm')
                        keys('\ue007')
                        wait_for(lambda: trap_action_complete(tick), 'Disarm slowing gas')
                    assert 'You disarmed the trap.' in browser.script("return document.querySelector('#message').textContent")
                    for tick in range(131545, 131621, 25):
                        browser.click('css selector', '[data-action="3"]')
                        wait_for(lambda: trap_action_complete(tick), 'Cross cleared corridor')
                    state = visible_state(browser)
                    assert state['progress'] == 'Character level 5 · 359 XP', state
                    assert state['position'] == 'Column 48, row 57', state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('gas527-reload', state)
                if expected == 'rank525':
                    tick = 119870
                    for action in [*('7' * 10 + '6' + '7' * 11 + '5'), '42']:
                        browser.click('css selector', f'[data-action="{action}"]')
                        tick += 600 if action == '42' else 25
                        wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}', 'Approach and search')
                    for tick in range(121645, 124046, 600):
                        browser.click('css selector', '#disarm')
                        keys('j\ue007')
                        wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}', 'Disarm trap')
                    wait_for(lambda: browser.script("return !!document.querySelector('.level-up-choice:enabled')"), 'Level 5')
                    browser.click('css selector', '[aria-label="Learn Shield"]')
                    wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Shield')
                    state = visible_state(browser)
                    assert state['progress'] == 'Character level 5 · 291 XP', state
                    assert (state['health'], state['mana']) == ('Health 35/35', 'Mana 21/21'), state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('rank525-reload', state)
                if expected in ('wraith425', 'fire425', 'earth527', 'green527', 'blue527', 'rank627', 'north627', 'escape627', 'vampire627', 'devil627', 'archer627', 'east627', 'safe627', 'fire627', 'phase627', 'volley627', 'pursuit627', 'wounded627', 'helm627', 'helm626'):
                    tick = {'wraith425': 107466, 'fire425': 117595, 'earth527': 127470, 'green527': 131620, 'blue527': 135395, 'rank627': 136770, 'north627': 138020, 'escape627': 139420, 'vampire627': 140295, 'devil627': 140920, 'archer627': 142795, 'east627': 142795, 'safe627': 143545, 'fire627': 144645, 'phase627': 146170, 'volley627': 146970, 'pursuit627': 148170, 'wounded627': 152670, 'helm627': 153595, 'helm626': 154345}[expected]
                    def advance(action, learn=None, *, bolt=False):
                        nonlocal tick
                        if action.isdigit():
                            browser.click('css selector', f'[data-action="{action}"]')
                            tick += 37 if tick < 116420 else 25
                        else:
                            spell = 'Lightning Bolt' if bolt else {'acid': 'Resist Acid', 'heal': 'Heal Minor Wounds', 'phase': 'Phase Door', 'shield': 'Shield'}.get(action, 'Magic Arrow')
                            browser.click('css selector', f'[aria-label="Cast {spell}"]')
                            if spell in ('Magic Arrow', 'Lightning Bolt'):
                                wait_for(lambda: browser.script("return !document.querySelector('#target-cursor').hidden"), f'Aim {spell}')
                                keys(action + '\ue007')
                                if learn:
                                    wait_for(lambda: browser.script("return !!document.querySelector('.level-up-choice:enabled')"), 'Level 6')
                                    browser.click('css selector', f'[aria-label="Learn {learn}"]')
                            tick += 50
                        wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}' and
                                 browser.script("return !document.querySelector('#save-character').disabled"), f'{expected} route {tick}')
                    if expected == 'east627':
                        for action in '11333311':
                            advance(action)
                        advance('phase')
                        for _ in range(10):
                            advance('acid')
                        state = visible_state(browser)
                        assert state['progress'] == 'Character level 6 · 774 XP', state
                        assert (state['health'], state['mana'], state['clock']) == ('Health 39/39', 'Mana 25/25', 'Clock 143545'), state
                        browser.click('css selector', '#save-character')
                        return browser.download(set()), ('east627-reload', state)
                    if expected == 'helm626':
                        for action in '113':
                            advance(action)
                        for spell in ('Phase Door', 'Resist Acid'):
                            browser.click('css selector', f'[aria-label="Cast {spell}"]')
                            browser.click('css selector', '#overdraw-confirmation button[value="yes"]')
                            tick += 50
                            wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}', spell)
                        for action in ['acid'] * 4 + ['heal'] * 3 + ['acid'] * 21 + ['phase'] * 3 + ['7', '9']:
                            advance(action)
                        state = visible_state(browser)
                        assert state['level'].endswith('26') and state['bag'].count('Helm of Storms') == 1, state
                        assert (state['health'], state['mana'], state['clock']) == ('Health 39/39', 'Mana 42/25', 'Clock 156120'), state
                        browser.click('css selector', '#save-character')
                        return browser.download(set()), ('helm626-reload', state)
                    if expected == 'helm627':
                        advance('1')
                        advance('phase')
                        for distance in (6, 4, 3):
                            advance('l' * distance, bolt=True)
                        advance('5')
                        advance('phase')
                        advance('hhhh', bolt=True)
                        advance('hh')
                        advance('phase')
                        advance('phase')
                        advance('uuuukk')
                        advance('6')
                        advance('uuukk', bolt=True)
                        advance('ukk')
                        assert visible_state(browser)['mana'] == 'Mana 0/25'
                        browser.click('css selector', '[aria-label="Cast Lightning Bolt"]')
                        browser.click('css selector', '#overdraw-confirmation button[value="yes"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#target-cursor').hidden"), 'Final bolt')
                        keys('k\ue007')
                        wait_for(lambda: browser.script("return !document.querySelector('#story').hidden"), 'Surtur defeat')
                        story = browser.script("return document.querySelector('#story-text').textContent")
                        assert 'Surtur' in story and 'ornate winged helm' in story, story
                        browser.click('css selector', '#continue-story')
                        wait_for(lambda: visible_state(browser)['clock'] == 'Clock 154320' and
                                 browser.script("return !document.querySelector('#save-character').disabled"), 'Close page 24')
                        tick = 154320
                        advance('1')
                        assert 'Helm of Storms' in browser.script("return document.querySelector('#ground').textContent")
                        browser.click('css selector', '#get-items')
                        wait_for(lambda: 'Helm of Storms' in visible_state(browser)['bag'] and
                                 browser.script("return !document.querySelector('#save-character').disabled"), 'Collect Helm')
                        state = visible_state(browser)
                        assert state['bag'].count('Helm of Storms') == 1, state
                        assert state['progress'] == 'Character level 6 · 1243 XP', state
                        assert (state['health'], state['mana'], state['clock']) == ('Health 15/39', 'Mana -3/25', 'Clock 154345'), state
                        browser.click('css selector', '#save-character')
                        return browser.download(set()), ('helm627-reload', state)
                    if expected in ('pursuit627', 'wounded627'):
                        # Each pair is the aim offset from Shade at that turn.
                        if expected == 'pursuit627':
                            actions = ['acid'] * 58 + ['phase'] * 4 + [
                                '5', (-12,0), (-11,0), (-9,0), (-8,0), (-6,0), (-5,0), (-3,0),
                                'phase', 'acid', '1', 'phase', '2', 'phase', 'acid', 'phase',
                                (7,0), (5,0), (4,0), '7', (3,0), '7', (1,0), 'phase', '4',
                                (6,0), (5,0), (3,0), 'phase', (5,8), (4,7)]
                            result = ('Health 13/39', 'Mana 66/25', 'Clock 152670')
                        else:
                            actions = [(2,5), (1,4), 'phase', 'phase', (-3,-6), (-2,-5), 'phase',
                                       (10,-2), (8,0), (7,0), (5,0), '6', (4,0), (2,0),
                                       'phase', (-5,7), 'heal', (-2,4), (-1,3)]
                            result = ('Health 22/39', 'Mana 22/25', 'Clock 153595')
                        for action in actions:
                            if isinstance(action, tuple):
                                dx, dy = action
                                advance(('h' if dx < 0 else 'l') * abs(dx) + ('k' if dy < 0 else 'j') * abs(dy), bolt=True)
                                assert 'The Lightning Bolt hit Surtur!' in browser.script("return document.querySelector('#message').textContent")
                            else:
                                advance(action)
                        state = visible_state(browser)
                        assert (state['health'], state['mana'], state['clock']) == result, state
                        browser.click('css selector', '#save-character')
                        return browser.download(set()), (expected + '-reload', state)
                    if expected == 'volley627':
                        # Opening the southern door costs an extra 25 ticks.
                        tick += 25
                        for action in '5555' + '7' * 17:
                            advance(action)
                        advance('acid')
                        for shots in (3, 2):
                            for _ in range(6):
                                advance('3')
                            for _ in range(shots):
                                advance('h' * 8, bolt=True)
                                assert 'The Lightning Bolt hit Surtur!' in browser.script("return document.querySelector('#message').textContent")
                        advance('phase')
                        state = visible_state(browser)
                        assert state['progress'] == 'Character level 6 · 899 XP', state
                        assert (state['health'], state['mana'], state['clock']) == ('Health 39/39', 'Mana 7/25', 'Clock 148170'), state
                        browser.click('css selector', '#save-character')
                        return browser.download(set()), ('volley627-reload', state)
                    if expected == 'phase627':
                        for action in ['acid'] * 12 + ['phase'] * 4:
                            advance(action)
                        state = visible_state(browser)
                        assert state['progress'] == 'Character level 6 · 899 XP', state
                        assert (state['health'], state['mana'], state['clock']) == ('Health 39/39', 'Mana 21/25', 'Clock 146970'), state
                        browser.click('css selector', '#save-character')
                        return browser.download(set()), ('phase627-reload', state)
                    if expected == 'fire627':
                        for action in ['7'] * 14 + ['acid'] * 2:
                            advance(action)
                        for _ in range(2):
                            for action in '333333':
                                advance(action)
                            for distance in (4, 3, 2):
                                advance('h' * distance, bolt=True)
                        for action in '3333':
                            advance(action)
                        advance('hhh', bolt=True)
                        for action in [*'43333', 'acid', 'acid']:
                            advance(action)
                        advance('hh', bolt=True)
                        advance('h')
                        assert 'The Fire Elemental is dead!' in browser.script("return document.querySelector('#message').textContent")
                        state = visible_state(browser)
                        assert state['progress'] == 'Character level 6 · 899 XP', state
                        assert (state['health'], state['mana'], state['clock']) == ('Health 39/39', 'Mana 1/25', 'Clock 146170'), state
                        browser.click('css selector', '#save-character')
                        return browser.download(set()), ('fire627-reload', state)
                    if expected == 'safe627':
                        for action in '8' + '7' * 11:
                            advance(action)
                        advance('acid')
                        for steps, distance in ((0, 5), (6, 5), (4, 4)):
                            for _ in range(steps):
                                advance('3')
                            for offset in range(distance, 2 if distance == 5 else 0, -1):
                                advance('h' * offset)
                        assert 'The Vampire is destroyed!' in browser.script("return document.querySelector('#message').textContent")
                        state = visible_state(browser)
                        assert state['progress'] == 'Character level 6 · 839 XP', state
                        assert (state['health'], state['mana'], state['clock']) == ('Health 39/39', 'Mana 18/25', 'Clock 144645'), state
                        browser.click('css selector', '#save-character')
                        return browser.download(set()), ('safe627-reload', state)
                    if expected == 'archer627':
                        for action in '113333111118':
                            advance(action)
                        browser.click('css selector', '[data-action="8"]')
                        tick += 50
                        wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}', 'Vampire melee')
                        assert 'You missed the Vampire!' in browser.script("return document.querySelector('#message').textContent")
                        for action in ['acid'] * 2 + ['y'] * 10:
                            advance(action)
                        assert 'The Vampire is destroyed!' in browser.script("return document.querySelector('#message').textContent")
                        for _ in range(5):
                            advance('acid')
                        state = visible_state(browser)
                        assert state['progress'] == 'Character level 6 · 839 XP', state
                        assert (state['health'], state['mana'], state['clock']) == ('Health 16/16', 'Mana 10/25', 'Clock 143995'), state
                        browser.click('css selector', '#save-character')
                        return browser.download(set()), ('archer627-reload', state)
                    if expected == 'devil627':
                        advance('acid')
                        for action in '6' + '7' * 10:
                            advance(action)
                        advance('phase')
                        for action in ['acid', 'acid', 'heal', 'heal'] * 2 + ['acid'] * 9:
                            advance(action)
                        assert visible_state(browser)['health'] == 'Health 39/39'
                        for action in ('5', '5', 'acid'):
                            advance(action)
                        for retreat, shots in ((0, 2), (4, 3), (4, 2)):
                            for _ in range(retreat):
                                advance('1')
                            for _ in range(shots):
                                advance('j' * 6, bolt=True)
                        assert 'The Spiked Devil is dead!' in browser.script("return document.querySelector('#message').textContent")
                        state = visible_state(browser)
                        assert state['progress'] == 'Character level 6 · 774 XP', state
                        assert (state['health'], state['mana'], state['clock']) == ('Health 39/39', 'Mana 6/25', 'Clock 142795'), state
                        browser.click('css selector', '#save-character')
                        return browser.download(set()), ('devil627-reload', state)
                    if expected == 'vampire627':
                        for distance in (5, 4, 3, 2):
                            advance('n' * distance, bolt=True)
                        advance('8')
                        for distance in (2, 1, 1):
                            advance('n' * distance, bolt=True)
                        advance('n')
                        assert 'The Spiked Devil is dead!' in browser.script("return document.querySelector('#message').textContent")
                        for action in ('phase', 'acid', 'heal', 'phase'):
                            advance(action)
                        state = visible_state(browser)
                        assert state['progress'] == 'Character level 6 · 714 XP', state
                        assert (state['health'], state['mana'], state['clock']) == ('Health 10/39', 'Mana 2/25', 'Clock 140920'), state
                        browser.click('css selector', '#save-character')
                        return browser.download(set()), ('vampire627-reload', state)
                    if expected == 'escape627':
                        for action in '4455' + '3' * 7:
                            advance(action)
                        for _ in range(2):
                            advance('3')
                            assert 'Surtur opens a gate!' in browser.script("return document.querySelector('#message').textContent")
                        assert visible_state(browser)['health'] == 'Health 10/39'
                        for action in ['phase'] * 2 + ['heal'] * 4 + ['acid'] * 5:
                            advance(action)
                        state = visible_state(browser)
                        assert state['progress'] == 'Character level 6 · 654 XP', state
                        assert (state['health'], state['mana'], state['clock']) == ('Health 39/39', 'Mana 25/25', 'Clock 140295'), state
                        browser.click('css selector', '#save-character')
                        return browser.download(set()), ('escape627-reload', state)
                    if expected == 'north627':
                        for action in ['acid'] * 14 + ['phase'] * 14:
                            advance(action)
                        state = visible_state(browser)
                        assert state['progress'] == 'Character level 6 · 654 XP', state
                        assert (state['health'], state['mana'], state['clock']) == ('Health 39/39', 'Mana 21/25', 'Clock 139420'), state
                        browser.click('css selector', '#save-character')
                        return browser.download(set()), ('north627-reload', state)
                    if expected == 'rank627':
                        for action in ['acid'] * 3 + ['phase'] * 4:
                            advance(action)
                        advance('b' * 5 + 'jjj')
                        for west in range(6, 0, -1):
                            advance('b' * west + 'j')
                        for _ in range(4):
                            advance('b')
                        advance('b', learn='Lightning Bolt')
                        state = visible_state(browser)
                        assert state['progress'] == 'Character level 6 · 614 XP', state
                        assert (state['health'], state['mana'], state['clock']) == ('Health 39/39', 'Mana 25/25', 'Clock 137720'), state
                        browser.click('css selector', '#save-character')
                        return browser.download(set()), ('rank627-reload', state)
                    if expected == 'blue527':
                        advance('shield')
                        for action in '337':
                            advance(action)
                        for east, south in ((10, 2), (11, 1), (12, 1), (13, 1), (12, 1), (11, 1)):
                            advance('n' * south + 'l' * (east - south))
                        for distance in range(10, 0, -1):
                            advance('l' * distance)
                        assert 'The Very Old Blue Dragon is dead!' in browser.script("return document.querySelector('#message').textContent")
                        for _ in range(9):
                            advance('acid')
                        state = visible_state(browser)
                        assert state['progress'] == 'Character level 5 · 544 XP', state
                        assert (state['health'], state['mana'], state['clock']) == ('Health 35/35', 'Mana 21/21', 'Clock 136770'), state
                        browser.click('css selector', '#save-character')
                        return browser.download(set()), ('blue527-reload', state)
                    if expected == 'green527':
                        for tick in (132220, 132820, 133170):
                            browser.click('css selector', '[data-action="42"]')
                            wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}' and browser.script("return !document.querySelector('#save-character').disabled"), 'Search near secret door')
                        assert 'You see a door smashed open!' in browser.script("return document.querySelector('#message').textContent")
                        for action in '7' * 11 + '8' + '7' * 5:
                            advance(action)
                        advance('shield')
                        advance('shield')
                        advance('n' + 'l' * 10)
                        for distance in range(10, 0, -1):
                            advance('l' * distance)
                        for _ in range(4):
                            advance('l')
                        assert 'The Very Old Green Dragon is dead!' in browser.script("return document.querySelector('#message').textContent")
                        assert visible_state(browser)['health'] == 'Health 7/35'
                        for action in ['heal'] * 3 + ['acid'] * 9 + ['heal'] * 3 + ['acid', 'acid', 'heal', 'acid']:
                            advance(action)
                        state = visible_state(browser)
                        assert state['progress'] == 'Character level 5 · 449 XP', state
                        assert (state['health'], state['mana'], state['clock']) == ('Health 35/35', 'Mana 20/21', 'Clock 135395'), state
                        browser.click('css selector', '#save-character')
                        return browser.download(set()), ('green527-reload', state)
                    if expected == 'earth527':
                        for action in ['acid'] * 5 + ['phase'] * 8:
                            advance(action)
                        for moves, distances in (('88', (9, 8, 7, 6, 5, 4)), ('33', (5, 4, 3, 2, 2)), ('43', (2, 1, 1, 1, 1))):
                            for action in moves:
                                advance(action)
                            for distance in distances:
                                advance('h' * distance)
                        assert 'The Earth Elemental is dead!' in browser.script("return document.querySelector('#message').textContent")
                        assert visible_state(browser)['health'] == 'Health 5/35'
                        for action in ['heal'] * 4 + ['acid'] * 9:
                            advance(action)
                        state = visible_state(browser)
                        assert state['progress'] == 'Character level 5 · 356 XP', state
                        assert (state['health'], state['mana'], state['clock']) == ('Health 35/35', 'Mana 20/21', 'Clock 129720'), state
                        browser.click('css selector', '#save-character')
                        return browser.download(set()), ('earth527-reload', state)
                    if expected == 'fire425':
                        for action in ['acid'] * 5 + ['yhh', 'yhh'] + list('3' * 10):
                            advance(action)
                        for distance in (7, 6, 5, 4, 4, 4):
                            advance('h' * distance)
                        for action in [*('2' + '3' * 9), 'heal', 'heal', 'acid', 'acid', '3', 'bhhhhhhh']:
                            advance(action)
                        for distance in (7, 6, 5, 4, 4, 4, 4):
                            advance('h' * distance)
                        assert 'The Fire Giant falls dead with a mighty crash!' in browser.script("return document.querySelector('#message').textContent")
                        for action in ['acid'] * 2 + ['heal'] * 2 + ['acid'] * 6:
                            advance(action)
                        state = visible_state(browser)
                        assert state['progress'] == 'Character level 4 · 287 XP', state
                        assert (state['health'], state['mana'], state['clock']) == ('Health 28/28', 'Mana 16/17', 'Clock 119870'), state
                        browser.click('css selector', '#save-character')
                        return browser.download(set()), ('fire425-reload', state)
                    for action in '3' * 15 + '73' * 113 + '7':
                        advance(action)
                    assert 'You feel faster' in browser.script("return document.querySelector('#message').textContent")
                    for action in [*'3233', 'ulll', 'lll', 'll', *'776', *('7' * 10)]:
                        advance(action)
                    for distance in (7, 6, 5, 4, 3, 2, 1, 1, 1):
                        advance('l' * distance)
                        assert 'The Magic Arrow hit the Abyss Wraith!' in browser.script("return document.querySelector('#message').textContent")
                    assert 'The Abyss Wraith is dead!' in browser.script("return document.querySelector('#message').textContent")
                    for _ in range(3):
                        advance('acid')
                    state = visible_state(browser)
                    assert state['progress'] == 'Character level 4 · 212 XP', state
                    assert (state['health'], state['mana'], state['clock']) == ('Health 28/28', 'Mana 6/17', 'Clock 117595'), state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('wraith425-reload', state)
                if isinstance(expected, tuple) and expected[0] in ('wraith425-reload', 'fire425-reload', 'rank525-reload', 'shield526-reload', 'cross527-reload', 'sleep526-reload', 'lure527-reload', 'gates527-reload', 'earth527-reload', 'gas527-reload', 'green527-reload', 'blue527-reload', 'rank627-reload', 'bolt627-reload', 'north627-reload', 'escape627-reload', 'vampire627-reload', 'devil627-reload', 'archer627-reload', 'east627-reload', 'safe627-reload', 'fire627-reload', 'phase627-reload', 'volley627-reload', 'pursuit627-reload', 'wounded627-reload', 'helm627-reload', 'helm626-reload'):
                    assert visible_state(browser) == expected[1]
                    if expected[0] in ('rank525-reload', 'shield526-reload', 'cross527-reload', 'sleep526-reload', 'lure527-reload', 'gates527-reload', 'earth527-reload', 'gas527-reload', 'green527-reload', 'blue527-reload', 'rank627-reload', 'bolt627-reload', 'north627-reload', 'escape627-reload', 'vampire627-reload', 'devil627-reload', 'archer627-reload', 'east627-reload', 'safe627-reload', 'fire627-reload', 'phase627-reload', 'volley627-reload', 'pursuit627-reload', 'wounded627-reload', 'helm627-reload', 'helm626-reload'):
                        assert browser.script("return !!document.querySelector('[aria-label=\"Cast Shield\"]')")
                    if expected[0] == 'east627-reload':
                        tick = 143545
                        for action in '8' + '7' * 17:
                            browser.click('css selector', f'[data-action="{action}"]')
                            tick += 25 if tick < 143945 else 50
                            wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}', 'West corridor')
                        assert visible_state(browser)['health'] == 'Health 32/32'
                        assert 'You feel nimbler!' in browser.script("return document.querySelector('#message').textContent")
                    if expected[0] == 'archer627-reload':
                        browser.click('css selector', '[aria-label="Cast Resist Acid"]')
                        wait_for(lambda: visible_state(browser)['clock'] == 'Clock 144045', 'Year rollover')
                        assert visible_state(browser)['mana'] == 'Mana 13/25'
                        assert 'You feel nimbler!' in browser.script("return document.querySelector('#message').textContent")
                    if expected[0] == 'devil627-reload':
                        for distance, tick in ((5, 142845), (3, 142895)):
                            browser.click('css selector', '[aria-label="Cast Lightning Bolt"]')
                            wait_for(lambda: browser.script("return !document.querySelector('#target-cursor').hidden"), 'Aim at Surtur')
                            keys('j' * distance + '\ue007')
                            wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}', 'Lightning Bolt')
                            assert 'The Lightning Bolt hit Surtur!' in browser.script("return document.querySelector('#message').textContent")
                        assert visible_state(browser)['health'] == 'Health 39/39'
                    if expected[0] == 'vampire627-reload':
                        browser.click('css selector', '[aria-label="Cast Resist Acid"]')
                        wait_for(lambda: visible_state(browser)['clock'] == 'Clock 140970', 'Vampire pursuit')
                        assert visible_state(browser)['mana'] == 'Mana 4/25'
                    if expected[0] == 'rank627-reload':
                        assert 'Lightning Bolt (3 mana)' in expected[1]['spells']
                        for tick in range(137770, 138021, 50):
                            browser.click('css selector', '[aria-label="Cast Lightning Bolt"]')
                            wait_for(lambda: browser.script("return !document.querySelector('#target-cursor').hidden"), 'Aim at Barrow Wight')
                            keys('j\ue007')
                            wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}', 'Lightning Bolt')
                        assert 'The Barrow Wight is dead!' in browser.script("return document.querySelector('#message').textContent")
                        state = visible_state(browser)
                        assert state['progress'] == 'Character level 6 · 654 XP', state
                        assert (state['health'], state['mana']) == ('Health 39/39', 'Mana 7/25'), state
                        browser.click('css selector', '#save-character')
                        return browser.download(set()), ('bolt627-reload', state)
                    print('PASS Firefox', expected[0], expected[1]['progress'])
                    return
                if expected == 'giant425':
                    tick = 99767
                    for action in '6777ppp6666' + '37' * 97:
                        if action == 'p':
                            browser.click('css selector', '[aria-label="Cast Phase Door"]')
                            tick += 75
                        else:
                            browser.click('css selector', f'[data-action="{action}"]')
                            tick += 37
                        wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}' and
                                 browser.script("return !document.querySelector('#save-character').disabled"), 'Southern room')
                    state = visible_state(browser)
                    assert (state['clock'], state['health'], state['mana']) == ('Clock 107466', 'Health 28/28', 'Mana 12/17'), state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('giant425-reload', state)
                if isinstance(expected, tuple) and expected[0] == 'giant425-reload':
                    assert visible_state(browser) == expected[1]
                    for step, action in enumerate('37373737', 1):
                        browser.click('css selector', f'[data-action="{action}"]')
                        tick = 107466 + 37 * step if step < 8 else 107800
                        wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}' and
                                 browser.script("return !document.querySelector('#save-character').disabled"), 'Fire Giant approach')
                        if step == 6:
                            assert browser.script("return document.querySelector('#message').textContent") == (
                                'The Fire Giant throws a boulder at you and hits!')
                            assert visible_state(browser)['health'] == 'Health 20/28'
                    assert browser.script("return document.querySelector('#message').textContent").splitlines() == [
                        'You missed the Fire Giant!', 'The Fire Giant hits you!']
                    state = visible_state(browser)
                    assert (state['health'], state['position']) == ('Health 5/28', 'Column 29, row 58'), state
                    print('PASS Firefox Level 25 southern room, restart, boulder and Fire Giant melee')
                    return
                if expected in ('ice425', 'spectre425', 'east425'):
                    for tick, spell in ((98229, 'Heal Minor Wounds'), (98279, 'Heal Minor Wounds'), (98329, 'Resist Acid')):
                        browser.click('css selector', f'[aria-label="Cast {spell}"]')
                        wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}', spell)
                    if expected in ('spectre425', 'east425'):
                        tick = 98329
                        for step, action in enumerate('3' * 8 + '2' * 12):
                            browser.click('css selector', f'[data-action="{action}"]')
                            tick += 25 if step < 16 else 37
                            wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}', 'Northeast gas passage')
                        browser.click('css selector', '[aria-label="Cast Magic Arrow"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#target-cursor').hidden"), 'Aim at Spectre')
                        keys('uul\ue007')
                        wait_for(lambda: visible_state(browser)['clock'] == 'Clock 98952' and
                                 browser.script("return !document.querySelector('#save-character').disabled"), 'Spectre on diagonal wall')
                        assert browser.script("return document.querySelector('#message').textContent") == 'The Magic Arrow hit the Spectre!'
                        if expected == 'east425':
                            for tick in (98989, 99026):
                                browser.click('css selector', '[data-action="6"]')
                                wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}', 'Approach gas trap')
                            browser.click('css selector', '[aria-label="Cast Phase Door"]')
                            wait_for(lambda: visible_state(browser)['clock'] == 'Clock 99101', 'Escape Spectre')
                            assert visible_state(browser)['position'] == 'Column 50, row 12'
                            for step in range(1, 19):
                                browser.click('css selector', '[data-action="5"]')
                                wait_for(lambda: visible_state(browser)['clock'] == f'Clock {99101 + 37 * step}' and
                                         browser.script("return !document.querySelector('#save-character').disabled"), 'Eastern corridor')
                        state = visible_state(browser)
                        if expected == 'east425':
                            assert (state['position'], state['health'], state['mana']) == (
                                'Column 50, row 30', 'Health 28/28', 'Mana 15/17'), state
                        browser.click('css selector', '#save-character')
                        return browser.download(set()), (expected + '-reload', state)
                    for tick in range(98354, 98505, 25):
                        browser.click('css selector', '[data-action="5"]')
                        wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}' and
                                 browser.script("return !document.querySelector('#save-character').disabled"), 'South passage')
                    state = visible_state(browser)
                    assert state['health'] == 'Health 28/28' and state['mana'] == 'Mana 17/17', state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('ice425-reload', state)
                if isinstance(expected, tuple) and expected[0] == 'east425-reload':
                    assert visible_state(browser) == expected[1]
                    browser.click('css selector', '[data-action="6"]')
                    wait_for(lambda: visible_state(browser)['clock'] == 'Clock 99804', 'Turn west')
                    assert visible_state(browser)['position'] == 'Column 49, row 31'
                    print('PASS Firefox Spectre escape, eastern corridor and restart')
                    return
                if isinstance(expected, tuple) and expected[0] == 'spectre425-reload':
                    assert visible_state(browser) == expected[1]
                    for tick in (98989, 99026, *range(99076, 99527, 50)):
                        browser.click('css selector', '[data-action="6"]')
                        wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}', 'Retreat from Spectre')
                    for tick, distance in enumerate((0, 8, 6, 4, 0), 1):
                        spell = 'Magic Arrow' if distance else 'Phase Door'
                        browser.click('css selector', f'[aria-label="Cast {spell}"]')
                        if distance:
                            wait_for(lambda: browser.script("return !document.querySelector('#target-cursor').hidden"), spell)
                            keys('b' * distance + '\ue007')
                        wait_for(lambda: visible_state(browser)['clock'] == f'Clock {99526 + tick * 100}', spell)
                    assert visible_state(browser)['health'] == 'Health 17/28'
                    browser.click('css selector', '[data-action="6"]')
                    wait_for(lambda: visible_state(browser)['clock'] == 'Clock 100076', 'Spectre resumes pursuit')
                    assert browser.script("return document.querySelector('#message').textContent").endswith('Killed by an Ice Devil')
                    print('PASS Firefox Spectre wall crossing, restart and pursuit after Phase Door')
                    return
                if isinstance(expected, tuple) and expected[0] == 'ice425-reload':
                    assert visible_state(browser) == expected[1]
                    browser.click('css selector', '[data-action="5"]')
                    wait_for(lambda: visible_state(browser)['clock'] == 'Clock 98554', 'Ice Devil melee')
                    message = browser.script("return document.querySelector('#message').textContent")
                    assert message.splitlines() == [
                        'You missed the Ice Devil!', 'The Very Old Red Dragon lashes you!',
                        'The Very Old Red Dragon tramples you!', 'The Ice Devil bites you!', 'The Ice Devil lashes you!',
                        'The Ice Devil attacks you 2 times and claws you 1 time!', 'Killed by an Ice Devil'], message
                    print('PASS Firefox Level 25 south passage, restart, dragon and Ice Devil melee')
                    return
                if expected == 'rank425':
                    tick = 96679
                    actions = [*'5333333rprrrr3333322', 'uuuuu', 'uuuu', 'uuu', 'uu', '6', '6', 'uu', 'uu',
                               *'77777777', 'llllll', 'lllll', 'llll', 'lll', 'll', 'll']
                    for action in actions:
                        if action.isdigit():
                            browser.click('css selector', f'[data-action="{action}"]')
                            tick += 25
                        else:
                            spell = {'r': 'Resist Acid', 'p': 'Phase Door'}.get(action, 'Magic Arrow')
                            browser.click('css selector', f'[aria-label="Cast {spell}"]')
                            if spell == 'Magic Arrow':
                                wait_for(lambda: browser.script("return !document.querySelector('#target-cursor').hidden"), 'Aim at statue')
                                keys(action + '\ue007')
                            tick += 50
                        if tick == 98179:
                            wait_for(lambda: browser.script("return !!document.querySelector('.level-up-choice:enabled')"), 'Level 4')
                            assert browser.script("return document.querySelector('#save-character').disabled")
                            browser.click('css selector', '[aria-label="Learn Heal Minor Wounds"]')
                        wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}' and
                                 browser.script("return !document.querySelector('#save-character').disabled"), f'Statue pursuit {tick}')
                        if tick == 96854:
                            assert browser.script("return document.querySelector('#message').textContent") == 'You are hit by an arrow!'
                            assert visible_state(browser)['health'] == 'Health 8/24'
                    state = visible_state(browser)
                    assert state['progress'] == 'Character level 4 · 142 XP' and 'Heal Minor Wounds' in state['spells'], state
                    assert (state['health'], state['mana']) == ('Health 14/28', 'Mana 17/17'), state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('rank4-reload', state)
                if isinstance(expected, tuple) and expected[0] == 'rank4-reload':
                    assert visible_state(browser) == expected[1]
                    for tick, hp in ((98229, 22), (98279, 28)):
                        browser.click('css selector', '[aria-label="Cast Heal Minor Wounds"]')
                        wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}' and
                                 browser.script("return !document.querySelector('#save-character').disabled"), 'Heal after restart')
                        assert visible_state(browser)['health'] == f'Health {hp}/28'
                    assert visible_state(browser)['mana'] == 'Mana 15/17'
                    print('PASS Firefox arrow trap, Animated Marble Statue, Level 4 healing and restart')
                    return
                if expected == 'wight25':
                    tick = 95779
                    for steps, volley in (('1177777', ('yyh', 'yh')), ('33333', ('hhhh', 'hhh', 'hh')),
                                          ('333333', ('hhhh', 'hhh', 'hh', 'h'))):
                        for action in steps:
                            browser.click('css selector', f'[data-action="{action}"]')
                            tick += 25
                            wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}', 'Keep distance from wight')
                        for aim in volley:
                            browser.click('css selector', '[aria-label="Cast Magic Arrow"]')
                            wait_for(lambda: browser.script("return !document.querySelector('#target-cursor').hidden"), 'Aim Magic Arrow')
                            keys(aim + '\ue007')
                            tick += 50
                            wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}' and
                                     browser.script("return !document.querySelector('#save-character').disabled"), 'Shoot wight')
                            message = 'The Magic Arrow hit the Tunnel Wight!'
                            if tick == 96679:
                                message += '\nThe Tunnel Wight is destroyed!'
                            actual = browser.script("return document.querySelector('#message').textContent")
                            assert actual == message, (tick, actual)
                    state = visible_state(browser)
                    assert state['progress'] == 'Character level 3 · 90 XP', state
                    assert (state['health'], state['mana']) == ('Health 12/24', 'Mana 4/13'), state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('wight-reload', state)
                if isinstance(expected, tuple) and expected[0] == 'wight-reload':
                    assert visible_state(browser) == expected[1]
                    print('PASS Firefox Level 25 Magic Arrow pursuit, Tunnel Wight kill and restart')
                    return
                if expected in ('wolf25', 'earn25'):
                    earn = expected == 'earn25'
                    approach = '51' * 6 + '5' if earn else '51'
                    for step, action in enumerate(approach, 1):
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: visible_state(browser)['clock'] == f'Clock {94704 + 25 * step}', 'Approach wolf')
                    for step, spell in enumerate(['Resist Acid'] * 4 + ['Phase Door'], 1):
                        browser.click('css selector', f'[aria-label="Cast {spell}"]')
                        wait_for(lambda: visible_state(browser)['clock'] == f'Clock {94704 + 25 * len(approach) + 50 * step}', spell)
                    if earn:
                        for selector, aim, tick in (
                            ('#bag li:nth-child(2) .use-item', 'njjj', 95379),
                            ('#bag li:first-child .use-item', 'jj', 95479),
                            ('[aria-label="Cast Sleep Monster"]', 'j', 95529),
                        ):
                            browser.click('css selector', selector)
                            wait_for(lambda: browser.script("return !document.querySelector('#target-cursor').hidden"), 'Aim at wolf')
                            keys(aim + '\ue007')
                            wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}', selector)
                        for step, action in enumerate('1515155', 1):
                            browser.click('css selector', f'[data-action="{action}"]')
                            tick = 95529 + 25 * step + (25 if step == 7 else 0)
                            wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}', 'Return to wolf')
                        browser.click('css selector', '[data-action="5"]')
                        wait_for(lambda: browser.script("return !!document.querySelector('.level-up-choice:enabled')"), 'Wolf XP')
                        assert browser.script("return document.querySelector('#save-character').disabled")
                        browser.click('css selector', '[aria-label="Learn Magic Arrow"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Learn Magic Arrow')
                        state = visible_state(browser)
                        assert state['progress'] == 'Character level 3 · 55 XP' and 'Magic Arrow' in state['spells'], state
                        assert (state['health'], state['mana'], state['clock']) == ('Health 10/24', 'Mana 13/13', 'Clock 95779'), state
                        browser.click('css selector', '#save-character')
                        return browser.download(set()), ('earned-wolf', state)
                    browser.click('css selector', '[aria-label="Cast Sleep Monster"]')
                    wait_for(lambda: browser.script("return !document.querySelector('#target-cursor').hidden"), 'Aim Sleep Monster')
                    keys('hh\ue007')
                    wait_for(lambda: visible_state(browser)['clock'] == 'Clock 95054' and
                             browser.script("return !document.querySelector('#save-character').disabled"), 'Sleep wolf')
                    state = visible_state(browser)
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('wolf-reload', state)
                if isinstance(expected, tuple) and expected[0] == 'earned-wolf':
                    assert visible_state(browser) == expected[1]
                    print('PASS Firefox White Wolf kill, Level 3 Magic Arrow and restart')
                    return
                if isinstance(expected, tuple) and expected[0] == 'wolf-reload':
                    assert visible_state(browser) == expected[1]
                    browser.click('css selector', '#bag li:nth-child(2) .use-item')
                    wait_for(lambda: browser.script("return !document.querySelector('#target-cursor').hidden"), 'Aim Cold Ball')
                    keys('hh\ue007')
                    wait_for(lambda: visible_state(browser)['clock'] == 'Clock 95154', 'Wake wolf')
                    assert visible_state(browser)['health'] == 'Health 3/18'
                    assert browser.script("return document.querySelector('#message').textContent") == (
                        'The Cold Ball hit the White Wolf!\nThe White Wolf bites you!')
                    print('PASS Firefox Level 25 sleep, restart, Cold Ball and White Wolf counterattack')
                    return
                if expected == 'back25':
                    browser.click('css selector', '[data-action="9"]')
                    wait_for(lambda: visible_state(browser)['clock'] == 'Clock 94604' and
                             browser.script("return !document.querySelector('#save-character').disabled"), 'Ascend to Level 25')
                    assert 'You feel weaker!' in browser.script("return document.querySelector('#message').textContent")
                    for tick in (94654, 94704):
                        browser.click('css selector', '[aria-label="Cast Phase Door"]')
                        if tick == 94704:
                            browser.click('css selector', '#overdraw-confirmation button[value="yes"]')
                        wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}' and
                                 browser.script("return !document.querySelector('#save-character').disabled"), 'Escape the Tunnel Wight')
                    state = visible_state(browser)
                    assert (state['level'], state['position'], state['health'], state['mana']) == (
                        'Level 25', 'Column 6, row 4', 'Health 8/18', 'Mana -1/9'), state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('fall-reload', state)
                if expected == 'pursuit26':
                    for step in range(1, 7):
                        browser.click('css selector', '[aria-label="Cast Phase Door"]')
                        wait_for(lambda: visible_state(browser)['clock'] == f'Clock {94229 + step * 50}' and
                                 browser.script("return !document.querySelector('#save-character').disabled"), f'Phase Door {step}')
                        if step == 2:
                            assert browser.script("return document.querySelector('#message').textContent") == 'The Bear-Man hits you!'
                    browser.click("css selector", "#get-items")
                    wait_for(lambda: browser.script("return !!document.querySelector('#bag .equipment-action:enabled')"), "Take cloak")
                    for tick in (94554, 94579):
                        browser.click("css selector", '[data-action="6"]')
                        wait_for(lambda: visible_state(browser)["clock"] == f"Clock {tick}" and
                                 browser.script("return !document.querySelector('#save-character').disabled"), "Reach stairs")
                    state = visible_state(browser)
                    assert "A Cloak" in state["bag"], state
                    assert (state['position'], state['health'], state['mana']) == ('Column 44, row 19', 'Health 8/18', 'Mana 1/9'), state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('fall-reload', state)
                if expected == 'upward27':
                    tick = 86754
                    actions = list(map(int, '882333333333333333433')) + ['Resist Acid', 'Resist Fear'] * 2
                    actions += [42] * 3 + [53] * 4 + [1, 5] * 49 + [1, 'Phase Door', 9]
                    for action in actions:
                        if action == 53:
                            browser.click('css selector', '#disarm')
                            keys('\ue007')
                        elif isinstance(action, str):
                            browser.click('css selector', f'[aria-label="Cast {action}"]')
                        else:
                            browser.click('css selector', f'[data-action="{action}"]')
                        tick += 50 if isinstance(action, str) else 600 if action in (42, 53) else 25
                        wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}' and
                                 browser.script("return !document.querySelector('#save-character').disabled"), f'{action} at {tick}')
                    state = visible_state(browser)
                    assert state['progress'] == 'Character level 2 · 27 XP' and state['mana'] == 'Mana 7/9', state
                    assert (state['level'], state['position'], state['health']) == ('Level 26', 'Column 52, row 5', 'Health 18/18'), state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('fall-reload', state)
                if expected == 'westball27':
                    for step, action in enumerate('111112332111188888', 1):
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: visible_state(browser)['clock'] == f'Clock {86304 + 25 * step}' and
                                 browser.script("return !document.querySelector('#save-character').disabled"), 'Northwest passage')
                    browser.click('css selector', '#get-items')
                    wait_for(lambda: browser.script("return document.querySelectorAll('#bag .use-item:enabled').length === 2"), 'Take Cold Ball')
                    state = visible_state(browser)
                    assert state['position'] == 'Column 19, row 15' and state['health'] == 'Health 18/18', state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('westball-reload', state)
                if isinstance(expected, tuple) and expected[0] == 'westball-reload':
                    assert visible_state(browser) == expected[1]
                    browser.click('css selector', '#bag li:nth-child(2) .use-item')
                    wait_for(lambda: browser.script("return !document.querySelector('#target-cursor').hidden"), 'Aim Cold Ball')
                    keys('yyy\ue007')
                    wait_for(lambda: visible_state(browser)['clock'] == 'Clock 86854', 'Cast Cold Ball')
                    assert browser.script("return document.querySelector('#message').textContent") == 'The Cold Ball expodes in midair!'
                    print('PASS Firefox Level 27 Cold Ball pickup, restart and cast')
                    return
                if expected == 'train27':
                    browser.click('css selector', '#get-items')
                    wait_for(lambda: browser.script("return !!document.querySelector('#bag .use-item:enabled')"), 'Keep Cold Bolt')
                    for action in [42] + [53] * 7 + [1, 42, 53, 53] + [1] * 4 + [5, 1, 42, 53]:
                        before = visible_state(browser)['clock']
                        if action == 53:
                            browser.click('css selector', '#disarm')
                            keys('\ue007')
                        else:
                            browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: visible_state(browser)['clock'] != before and
                                 browser.script("return !document.querySelector('#save-character').disabled"), f'Trap action {action} after {before}')
                    state = visible_state(browser)
                    assert state['progress'] == 'Character level 2 · 24 XP' and state['health'] == 'Health 18/18', state
                    assert state['clock'] == 'Clock 86304' and state['position'] == 'Column 20, row 31', state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('fall-reload', state)
                if expected == 'bolt27':
                    browser.click('css selector', '#get-items')
                    wait_for(lambda: browser.script("return !!document.querySelector('#bag .use-item:enabled')"), 'Take Cold Bolt')
                    browser.click('css selector', '#bag .use-item')
                    wait_for(lambda: browser.script("return !document.querySelector('#target-cursor').hidden"), 'Aim Cold Bolt')
                    keys('kkk\ue007')
                    wait_for(lambda: visible_state(browser)['clock'] == 'Clock 76154' and
                             browser.script("return !document.querySelector('#save-character').disabled"), 'Fire Cold Bolt')
                    assert browser.script("return document.querySelector('#message').textContent") == 'The Cold Bolt expodes in midair!'
                    state = visible_state(browser)
                    assert state['mana'] == 'Mana 0/9' and state['health'] == 'Health 18/18', state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('fall-reload', state)
                if isinstance(expected, tuple) and expected[0] == 'surtur-reload':
                    assert visible_state(browser) == expected[1]
                    browser.click('css selector', '[data-action="1"]')
                    wait_for(lambda: browser.script("return document.activeElement.id === 'new-character'"), 'Surtur lightning')
                    message = browser.script("return document.querySelector('#message').textContent")
                    assert message.splitlines() == ['You missed Surtur!', 'Surtur calls lightning down on you!',
                                                    'Killed by The Demon Lord Surtur'], message
                    print('PASS Firefox fresh Surtur introduction, restart and lightning death')
                    return
                if expected == 'engage27':
                    for action, tick in ((1, 78002), (2, 78039)):
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}' and
                                 browser.script("return !document.querySelector('#save-character').disabled"), 'Approach Surtur')
                    browser.click('css selector', '[data-action="1"]')
                    wait_for(lambda: browser.script("return !document.querySelector('#story').hidden"), 'Surtur introduction')
                    assert browser.script("return document.querySelector('#story-text').textContent").startswith('As you attack Surtur')
                    browser.click('css selector', '#continue-story')
                    wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Close story')
                    state = visible_state(browser)
                    assert (state['clock'], state['position'], state['health']) == ('Clock 78114', 'Column 15, row 9', 'Health 18/18'), state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('surtur-reload', state)
                if expected in ('passspell21', 'passspell26', 'flight27', 'ridge27', 'firepath27', 'near27'):
                    if expected in ('flight27', 'ridge27'):
                        actions = [2, None, 1, 1, 1]
                        tick, move_cost, cast_cost = 68671, 37, 75
                        landing, destination = (68932, 'Column 13, row 44'), ('Level 27', 'Health 6/18', 'Mana 0/9')
                        if expected == 'ridge27':
                            actions += [59] + [5, 1] * 3 + [None]
                            landing, destination = (75929, 'Column 20, row 36'), ('Level 27', 'Health 18/18', 'Mana 0/9')
                    elif expected == 'near27':
                        actions = [3, 7] * 17 + [3] * 4 + [1] * 4 + [None]
                        tick, move_cost, cast_cost = 76336, 37, 75
                        landing, destination = (77965, 'Column 14, row 11'), ('Level 27', 'Health 18/18', 'Mana -1/9')
                    elif expected == 'firepath27':
                        actions = [1] * 11
                        tick, move_cost, cast_cost = 75929, 37, 75
                        landing, destination = (76336, 'Column 20, row 25'), ('Level 27', 'Health 16/18', 'Mana 0/9')
                    elif expected == 'passspell26':
                        # The open-door step and Phase Door cost 75 ticks under slowing gas.
                        actions = [4, 6] + [7] * 10 + [6] * 4 + [7] * 5 + [6] + [2, 6] * 15 + [None] * 2 + [7] * 3 + [8, 8, 10]
                        tick, move_cost, cast_cost = 66337, 37, 75
                        landing, destination = (68449, 'Column 8, row 27'), ('Level 27', 'Health 6/18', 'Mana 1/9')
                    else:
                        actions = [6, 2] * 9 + [None] * 5 + [3] * 6 + [10]
                        tick, move_cost, cast_cost = 63594, 25, 50
                        landing, destination = (64294, 'Column 23, row 59'), ('Level 22', 'Health 18/18', 'Mana 4/9')
                    for step, action in enumerate(actions):
                        selector = '[aria-label="Cast Phase Door"]' if action is None else f'[data-action="{action}"]'
                        browser.click('css selector', selector)
                        if expected == 'near27' and action is None:
                            browser.click('css selector', '#overdraw-confirmation button[value="yes"]')
                        door = (expected, step) in (('passspell26', 11), ('flight27', 4), ('ridge27', 4))
                        if action == 59:
                            tick = 75632
                        else:
                            tick += cast_cost if action is None or door else move_cost
                        wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}' and
                                 browser.script("return !document.querySelector('#save-character').disabled"), f'{selector} at {tick}')
                        if tick == landing[0]:
                            assert visible_state(browser)['position'] == landing[1]
                    state = visible_state(browser)
                    assert state['progress'] == 'Character level 2 · 14 XP', state
                    assert (state['level'], state['health'], state['mana']) == destination, state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('fall-reload', state)
                if expected in ('cast-sleep19', 'dragon-sleep19'):
                    dragon = expected == 'dragon-sleep19'
                    if dragon:
                        for action in [4] + [5] * 7:
                            browser.click('css selector', f'[data-action="{action}"]')
                            wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Approach dragon')
                    clock = 'Clock 55469' if dragon else 'Clock 55269'
                    browser.click('css selector', '[aria-label="Cast Sleep Monster"]')
                    browser.click('css selector', '#overdraw-confirmation button[value="yes"]')
                    wait_for(lambda: browser.script("return !document.querySelector('#target-cursor').hidden"), 'Aim Sleep Monster')
                    keys(('j' if dragon else 'n') + '\ue007')
                    wait_for(lambda: visible_state(browser)['clock'] == clock and
                             browser.script("return !document.querySelector('#save-character').disabled"), 'Resolve Sleep Monster')
                    state = visible_state(browser)
                    assert (state['mana'], state['health']) == ('Mana -2/5', 'Health 2/11'), state
                    if dragon:
                        assert browser.script("return document.querySelector('#message').textContent") == (
                            'You see the Ancient Red Dragon fall asleep!')
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('fall-reload', state)
                if expected == 'learn19':
                    for action in (4, 3, 5, 5, 4, 1, 4, 7, 5, 5, 5, 4, 4):
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Leave book room')
                    browser.click('css selector', '[aria-label="Use A Book of Spells"]')
                    wait_for(lambda: visible_state(browser)['clock'] == 'Clock 55219', 'Read spellbook')
                    state = visible_state(browser)
                    assert state['position'] == 'Column 33, row 23' and state['health'] == 'Health 2/11', state
                    assert 'Sleep Monster' in state['spells'] and state['bag'] == 'Empty', state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('fall-reload', state)
                if expected == 'book6':
                    for action in (2, 2, 7, 7, '#get-items', '[aria-label="Use A Book of Spells"]'):
                        selector = action if isinstance(action, str) else f'[data-action="{action}"]'
                        browser.click('css selector', selector)
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), selector)
                    state = visible_state(browser)
                    assert state['clock'] == 'Clock 5751' and 'Phase Door' in state['spells'], state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('book6-restart', state)
                if isinstance(expected, tuple) and expected[0] == 'book6-restart':
                    assert visible_state(browser) == expected[1]
                    browser.click('css selector', '[aria-label="Cast Phase Door"]')
                    wait_for(lambda: visible_state(browser)['clock'] == 'Clock 5801', 'Cast Phase Door')
                    for action in (7, 7, 8, 8) + (7,) * 11:
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Approach Wraith')
                    assert visible_state(browser)['position'] == 'Column 33, row 48'
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), 'escape6'
                if expected == 'escape6':
                    browser.click('css selector', '[aria-label="Cast Phase Door"]')
                    wait_for(lambda: visible_state(browser)['position'] == 'Column 27, row 49', 'Escape Wraith')
                    for action in (1, 1, 10):
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Descend to Level 7')
                    state = visible_state(browser)
                    assert (state['level'], state['health'], state['clock']) == ('Level 7', 'Health 7/11', 'Clock 6301'), state
                    message = browser.script("return document.querySelector('#message').textContent")
                    browser.click('css selector', '#save-character')
                    saved = browser.download(set())
                    assert 'recovery' not in message, (state, message, saved)
                    return saved, ('book7-restart', state)
                if isinstance(expected, tuple) and expected[0] == 'book7-restart':
                    assert visible_state(browser) == expected[1]
                    print('PASS Firefox Phase Door, Wraith escape, Level 7 descent and restart')
                    return
                if expected == 'rat-escape':
                    for selector in ('[aria-label="Cast Phase Door"]', '[data-action="8"]', '[data-action="1"]', '[data-action="10"]'):
                        browser.click('css selector', selector)
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), selector)
                    state = visible_state(browser)
                    assert (state['level'], state['clock'], state['health']) == ('Level 8', 'Clock 20001', 'Health 11/11'), state
                    message = browser.script("return document.querySelector('#message').textContent")
                    browser.click('css selector', '#save-character')
                    saved = browser.download(set())
                    assert 'recovery' not in message, (state, message, saved)
                    return saved, ('rat8-restart', state)
                if isinstance(expected, tuple) and expected[0] == 'rat8-restart':
                    assert visible_state(browser) == expected[1]
                    print('PASS Firefox Rat-Man escape, Level 8 descent and restart')
                    return
                if expected in ('rat7', 'rat7-south'):
                    ticks = (11001, 11051, 11101, 11151) if expected == 'rat7' else (19926, 19976, 20026)
                    for tick in ticks:
                        browser.click('css selector', '[data-action="5"]')
                        wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}', 'Fight Rat-Man')
                        attack = {19926: 'You slash at air as the Rat-Man dances back.',
                                  20026: 'The Rat-Man dodges your swing!'}.get(tick, 'You hit the Rat-Man!')
                        lines = [attack, 'The Rat-Man missed you!' if tick == ticks[1] else 'The Rat-Man hits you!']
                        if tick == ticks[-1]:
                            lines.append('Killed by a Rat-Man')
                        message = browser.script("return document.querySelector('#message').textContent")
                        assert message.splitlines() == lines, message
                    assert browser.script("return document.activeElement.id === 'new-character'")
                    print('PASS Firefox Level 7 Rat-Man combat and death')
                    return
                if expected == 'wraith6':
                    for drain in ('You lose  Mana', 'You feel stupider!'):
                        browser.click('css selector', '[data-action="7"]')
                        wait_for(lambda: drain in browser.script("return document.querySelector('#message').textContent"), drain)
                    assert visible_state(browser)['clock'] == 'Clock 6276'
                    print('PASS Firefox Pale Wraith mana and intelligence drain')
                    return
                if expected == 'thief6':
                    for action in (59, 1, 1, 1, 1):
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Approach thief')
                    assert visible_state(browser)['clock'] == 'Clock 7401'
                    hit = 'The Smirking Sneak Thief hits you!'
                    for tick, messages in (
                        (7451, ['You slash at air as the Smirking Sneak Thief dances back.', hit, hit]),
                        (7501, ['You missed the Smirking Sneak Thief!', 'You feel a tug on your purse']),
                    ):
                        browser.click('css selector', '[data-action="1"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Attack thief')
                        message = browser.script("return document.querySelector('#message').textContent")
                        assert message.splitlines() == messages, message
                        state = visible_state(browser)
                        assert (state['clock'], state['health']) == (f'Clock {tick}', 'Health 3/11'), state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('thief6-restart', state)
                if isinstance(expected, tuple) and expected[0] == 'thief6-restart':
                    assert visible_state(browser) == expected[1]
                    print('PASS Firefox Level 6 Smirking Sneak Thief melee, purse attempt and restart')
                    return
                if expected == 'west-stair5':
                    for action in (8,) + (7,) * 34 + (5, 5):
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'West stair')
                    state = visible_state(browser)
                    assert (state['position'], state['clock']) == ('Column 9, row 40', 'Clock 5526'), state
                    browser.click('css selector', '[data-action="10"]')
                    wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Descend')
                    state = visible_state(browser)
                    assert (state['level'], state['clock'], state['health']) == ('Level 6', 'Clock 5551', 'Health 6/11'), state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('west-stair6', state)
                if isinstance(expected, tuple) and expected[0] == 'west-stair6':
                    assert visible_state(browser) == expected[1]
                    print('PASS Firefox Level 5 western stair and Level 6 restart')
                    return
                if expected in ('glyph5', 'ogre5'):
                    glyph = expected == 'glyph5'
                    for action in ((6, 5, 5) if glyph else ()):
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Approach glyph')
                    browser.click('css selector', '[data-action="5"]' if glyph else '[data-action="8"]')
                    wait_for(lambda: browser.script("return document.activeElement.id === 'new-character'"), expected)
                    message = browser.script("return document.querySelector('#message').textContent")
                    lines = (['You missed the Bandit!', 'The Large Snake bites you!', 'Killed by a Large Snake']
                             if glyph else ['You missed the Huge Ogre!', 'The Huge Ogre hits you!', 'Killed by a Huge Ogre'])
                    assert message.splitlines() == lines, message
                    print('PASS Firefox Level 5', lines[-1])
                    return
                if expected in ('creeper5', 'east5'):
                    route = '3333355' if expected == 'creeper5' else '3' * 8 + '1' * 9 + '33'
                    for action in '222355g' + route:
                        selector = '#get-items' if action == 'g' else f'[data-action="{action}"]'
                        browser.click('css selector', selector)
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), selector)
                    state = visible_state(browser)
                    if expected == 'east5':
                        assert (state['clock'], state['position'], state['health']) == (
                            'Clock 4851', 'Column 41, row 17', 'Health 10/11'), state
                        browser.click('css selector', '#save-character')
                        saved = browser.download(set())
                        from check_shade_landing import check_saved_actors
                        check_saved_actors(saved.read_bytes(), {'actors': [(96, 39, 19, 0x0f, 4882)]})
                        print('PASS Firefox Level 5 eastern passage and Giant Bat turn')
                        return
                    assert (state['clock'], state['position'], state['health']) == (
                        'Clock 4551', 'Column 36, row 28', 'Health 9/11'), state
                    browser.click('css selector', '[data-action="5"]')
                    wait_for(lambda: browser.script("return document.activeElement.id === 'new-character'"), 'Creeper death')
                    message = browser.script("return document.querySelector('#message').textContent")
                    assert message.splitlines() == [
                        'The Carrion Creeper avoids your blow.',
                        'The Carrion Creeper attacks you 6 times and hits you 6 times!',
                        'Killed by a Carrion Creeper'], message
                    print('PASS Firefox Level 5 Carrion Creeper death flow')
                    return
                if isinstance(expected, tuple) and expected[0] == 'goblin5-restart':
                    assert visible_state(browser) == expected[1]
                    for action in '222355g11111111':
                        selector = '#get-items' if action == 'g' else f'[data-action="{action}"]'
                        browser.click('css selector', selector)
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), selector)
                    state = visible_state(browser)
                    assert (state['clock'], state['position'], state['health']) == (
                        'Clock 4576', 'Column 44, row 39', 'Health 4/11'), (
                        browser.script("return document.querySelector('#message').textContent"), state)
                    assert 'Wand' in state['bag']
                    browser.click('css selector', '#save-character')
                    saved = browser.download(set())
                    raw = saved.read_bytes()
                    offset = int.from_bytes(raw[12:14], 'little')
                    assert raw[offset+60:offset+64].hex() == '30734d40'
                    from check_shade_landing import check_saved_actors
                    check_saved_actors(raw, {'actors': [(73, 32, 14, 15, 4630)]})
                    return saved, ('road5', state)
                if isinstance(expected, tuple) and expected[0] == 'road5':
                    assert visible_state(browser) == expected[1]
                    browser.click('css selector', '[data-action="59"]')
                    wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Rest')
                    state = visible_state(browser)
                    assert (state['clock'], state['position'], state['health']) == (
                        'Clock 5126', 'Column 44, row 39', 'Health 5/11'), state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('road5-restart', state)
                if expected == 'road5-north':
                    for tick in (5176, 5201):
                        browser.click('css selector', '[data-action="1"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'North')
                        state = visible_state(browser)
                        assert state['clock'] == f'Clock {tick}', state
                    assert (state['position'], state['health']) == ('Column 44, row 38', 'Health 3/11')
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), ('north5-restart', state)
                if isinstance(expected, tuple) and expected[0] == 'north5-restart':
                    assert visible_state(browser) == expected[1]
                    print('PASS Firefox Level 5 north passage and restart')
                    return
                if isinstance(expected, tuple) and expected[0] == 'road5-restart':
                    assert visible_state(browser) == expected[1]
                    for tick in range(5151, 5402, 25):
                        browser.click('css selector', '[data-action="5"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'South')
                        message = browser.script("return document.querySelector('#message').textContent")
                        assert not message.strip(), message
                        assert visible_state(browser)['clock'] == f'Clock {tick}'
                    assert visible_state(browser)['position'] == 'Column 44, row 50'
                    for action in (6, 6, 5, 5, 42):
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Search')
                    message = browser.script("return document.querySelector('#message').textContent")
                    assert message.splitlines() == ['The Giant Bat bites you!', 'You are interrupted!'], message
                    state = visible_state(browser)
                    assert (state['clock'], state['health']) == ('Clock 5651', 'Health 5/11'), state
                    browser.click('css selector', '[data-action="1"]')
                    wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Attack bat')
                    message = browser.script("return document.querySelector('#message').textContent")
                    assert message.splitlines() == ["You crush the Giant Bat's skull into jelly.", 'The Giant Bat is dead!'], message
                    state = visible_state(browser)
                    assert (state['clock'], state['health']) == ('Clock 5701', 'Health 5/11'), state
                    for action, tick, hp, messages in (
                        (42, 6001, 6, ['You are interrupted!']),
                        (1, 6051, 4, ['The Bandit evades your swing!', 'The Bandit fires an arrow at you and hits!']),
                    ):
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Bandit')
                        message = browser.script("return document.querySelector('#message').textContent")
                        assert message.splitlines() == messages, message
                        state = visible_state(browser)
                        assert (state['clock'], state['health']) == (f'Clock {tick}', f'Health {hp}/11'), state
                    browser.click('css selector', '[data-action="1"]')
                    wait_for(lambda: browser.script("return document.activeElement.id === 'new-character'"), 'Bandit death')
                    message = browser.script("return document.querySelector('#message').textContent")
                    assert message.splitlines() == [
                        'You deal the Bandit a solid blow!', 'The Bandit hits you!', 'Killed by a Bandit'], message
                    print('PASS Firefox Level 5 Goblin, Large Snake, teleport, restart, bat kill and Bandit death flow')
                    return
                if expected == 'goblin5':
                    for selector in ('[data-action="3"]', '#get-items'):
                        browser.click('css selector', selector)
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), selector)
                    assert 'An Amulet' in visible_state(browser)['bag']
                    # CASTLE2 segment 5 with the saved creature order and random state.
                    for action, tick, hp, attack, rng in (
                        (8, 4126, 8, 'You deal the Goblin a crushing blow!\nThe Goblin is dead!', '32eeebbc'),
                        (5, 4176, 8, 'You hit the Large Snake in the head!', '3668dc4e'),
                        (5, 4226, 9, 'The Large Snake dodges your swing!', '7bca6158'),
                    ):
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Melee')
                        message = browser.script("return document.querySelector('#message').textContent")
                        assert message == attack + '\nThe Large Snake missed you!', message
                        state = visible_state(browser)
                        assert (state['clock'], state['health'], state['progress']) == (
                            f'Clock {tick}', f'Health {hp}/11', 'Character level 1 · 1 XP'), state
                        previous = set(browser.directory.glob('*.sav'))
                        browser.click('css selector', '#save-character')
                        saved = browser.download(previous)
                        raw = saved.read_bytes()
                        offset = int.from_bytes(raw[12:14], 'little')
                        assert raw[offset+60:offset+64].hex() == rng
                    return saved, ('goblin5-restart', state)
                if expected == 'bat4':
                    from check_shade_landing import check_saved_actors
                    # CASTLE2 movement dispatcher, two south steps from tick 3926.
                    for y, tick, bat_y, due in [(18, 3951, 42, 3958), (19, 3976, 41, 3991)]:
                        browser.click('css selector', '[data-action="5"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Bat corridor')
                        state = visible_state(browser)
                        assert (state['position'], state['clock']) == (f'Column 44, row {y}', f'Clock {tick}'), (
                            browser.script("return document.querySelector('#message').textContent"), state)
                        previous = set(browser.directory.glob('*.sav'))
                        browser.click('css selector', '#save-character')
                        saved = browser.download(previous)
                        raw = saved.read_bytes()
                        offset = int.from_bytes(raw[12:14], 'little')
                        assert raw[offset+56:offset+64] == b'C2R1' + bytes.fromhex('787d0a53')
                        check_saved_actors(raw, {'actors': [(96, 44, bat_y, 15, due)]})
                    return saved, state
                if expected == 'bat8':
                    for action in map(int, '3333455555'):
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#new-character').disabled"),
                                 'Level 8 corridor')
                    state = visible_state(browser)
                    assert state['clock'] == 'Clock 10576' and state['position'] == 'Column 29, row 28', state
                    assert browser.script("return document.querySelector('#message').textContent").splitlines() == [
                        'The Manticore bites you!', 'Killed by a Manticore']
                    assert browser.script("return document.activeElement.id === 'new-character'")
                    print('PASS Level 8 Firefox Giant Bat and Manticore route')
                    return
                if expected == 'recorded8':
                    state = visible_state(browser)
                    assert state['level'] == 'Level 8' and state['position'] == 'Column 24, row 22', state
                    assert state['health'] == 'Health 11/11' and state['clock'] == 'Clock 10301', state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), state
                if expected == 'corridor7':
                    return descend_from_seventh(browser)
                if expected == 'search7':
                    for action, tick, column in [(42, 5251, 19), (3, 5301, 20)]:
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}', 'Secret door')
                        state = visible_state(browser)
                        assert state['position'] == f'Column {column}, row 59' and state['health'] == 'Health 5/11'
                        if action == 42:
                            assert browser.script("return document.querySelector('#message').textContent.trim()") == 'You find a secret door!'
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), state
                if expected == 'north6':
                    return descend_from_north(browser)
                if expected is None:
                    return descend_from_shade(browser)
                if expected in ('shade-turn6', 'shade-exit6'):
                    south = expected == 'shade-exit6'
                    route = [(4, 19, 3), (4, 20, 4), (4, 21, 5), (2, 22, 4),
                             (2, 23, 3), (3, 24, 3), (5, 24, 4), (5, 24, 5)]
                    if south:
                        route = [(4, 19, 3)] + [(5, 19, y) for y in range(4, 11)]
                    for i, (action, x, y) in enumerate(route, 1):
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"),
                                 'Level 6 movement')
                        state = visible_state(browser)
                        assert state['position'] == f'Column {x}, row {y}', state
                        clock = 3176 + i * 25 + (25 if south and y >= 6 else 0)  # Open door
                        assert state['clock'] == f'Clock {clock}' and state['health'] == 'Health 3/11'
                        message = browser.script("return document.querySelector('#message').textContent.trim()")
                        assert message == ('The Smirking Sneak Thief missed you!' if not south and i == len(route) else ''), message
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), state
                if expected == 'shade-render5':
                    state = visible_state(browser)
                    assert (state['level'], state['health'], state['clock']) == ('Level 5', 'Health 3/11', 'Clock 3101')
                    colors = browser.script("""const ctx = document.querySelector('#scene').getContext('2d');
                        return new Set(new Uint32Array(ctx.getImageData(928,896,32,32).data.buffer)).size""")
                    assert colors > 1, 'Missing creature on the Level 5 floor'
                    print('PASS Level 5 Firefox terrain and creature reload')
                    return descend_from_fifth(browser)
                if expected == 'terrain30':
                    state = visible_state(browser)
                    assert (state['level'], state['position'], state['clock']) == ('Level 6', 'Column 13, row 33', 'Clock 35826')
                    assert browser.script('''const ctx = document.querySelector('#scene').getContext('2d');
                        return new Set(new Uint32Array(ctx.getImageData(416,1248,32,32).data.buffer)).size > 1''')
                    print('PASS Firefox Level 6 terrain 30')
                    return
                if expected in ('interrupt24', 'dragon24', 'water27', 'bear6'):
                    if expected == 'bear6':
                        actions, killer = [42, 3, 3, 3], 'Brown Bear'
                    elif expected == 'interrupt24':
                        actions, killer = [5, 5, 5, 5, 4, 3, 42, 42], 'Horned Devil'
                    elif expected == 'water27':
                        actions, killer = '444', 'Water Elemental'
                    else:
                        actions, killer = 'P87777777777777PPP811111111', 'Very Old White Dragon'
                    for action in actions[:-1]:
                        before = visible_state(browser)['clock']
                        selector = '[aria-label="Cast Heal Minor Wounds"]' if action == 'P' else f'[data-action="{action}"]'
                        browser.click('css selector', selector)
                        wait_for(lambda: visible_state(browser)['clock'] != before and
                                 browser.script("return !document.querySelector('#save-character').disabled"), expected)
                    browser.click('css selector', f'[data-action="{actions[-1]}"]')
                    wait_for(lambda: browser.script("return document.activeElement.id === 'new-character'"), expected)
                    message = browser.script("return document.querySelector('#message').textContent")
                    assert message.endswith('Killed by a ' + killer), message
                    print('PASS Firefox death', expected, killer)
                    return
                if expected == 'render14' or expected == 'wake17':
                    level, position, clock = (14, 'Column 33, row 58', 49876) if expected == 'render14' else (17, 'Column 31, row 32', 52226)
                    browser.click('css selector', '[data-action="1"]')
                    wait_for(lambda: visible_state(browser)['clock'] == f'Clock {clock}', expected)
                    state = visible_state(browser)
                    assert (state['level'], state['position']) == (f'Level {level}', position), state
                    print('PASS Firefox reload and north step', expected)
                    return
                if expected in ('vampire23', 'vampire23-restart'):
                    restart = expected == 'vampire23-restart'
                    actions = [4] * 8 if restart else [*'3344444333344', 42, 42, *'5544444444466654']
                    if restart:
                        assert visible_state(browser)['health'] == 'Health 17/23'
                    for action in actions:
                        before = visible_state(browser)['clock']
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: visible_state(browser)['clock'] != before and
                                 browser.script("return !document.querySelector('#save-character').disabled"), expected)
                    state = visible_state(browser)
                    if not restart:
                        assert (state['health'], state['clock']) == ('Health 17/23', 'Clock 62901'), state
                        browser.click('css selector', '#save-character')
                        return browser.download(set())
                    assert (state['health'], state['clock']) == ('Health 1/6', 'Clock 63301'), state
                    browser.click('css selector', '[data-action="4"]')
                    wait_for(lambda: browser.script("return document.activeElement.id === 'new-character'"), 'Vampire death')
                    message = browser.script("return document.querySelector('#message').textContent")
                    assert message.endswith('Killed by a Vampire'), message
                    print('PASS Firefox Vampire drain, restart and death')
                    return
                if isinstance(expected, str) and expected in RANK_THREE_DESCENTS:
                    actions, level, clock, health, mana, xp = RANK_THREE_DESCENTS[expected]
                    rank, max_hp, max_mana = (4, 34, 14) if expected.startswith('rank4-') or expected in ('wolf9-win', 'trained170', 'west10-rank4', 'east10-rank4') else (3, 25, 12)
                    if expected.startswith("rank7-"):
                        rank, max_hp, max_mana = 7, 53, 24
                    if expected in ("rank7-return27", "rank7-shelter26", "rank7-pursuit26", "rank7-gate26", "rank7-pair26", "rank7-vamp26", "rank7-fiend26", "rank7-spent26"):
                        max_hp = 36
                    if expected.startswith('rank6-'):
                        rank, max_hp, max_mana = 6, 47, 22
                    if expected.startswith('rank5-'):
                        rank, max_hp, max_mana = 5, 39, 18
                    landing = (f'Level {level}', f'Clock {clock}', f'Health {health}/{max_hp}', f'Mana {mana}/{max_mana}')
                    if expected == 'rank6-iron27':
                        browser.click('css selector', '#get-items')
                        wait_for(lambda: browser.script("return document.querySelector('#message').textContent") ==
                                 '2169 pieces of Copper', 'Collect copper')
                    if expected == 'rank6-armor27':
                        browser.click('css selector', '#get-items')
                        wait_for(lambda: browser.script("return !!document.querySelector('#bag .equipment-action:enabled')"), 'Get studded leather')
                    for step, action in enumerate(actions, 1):
                        before = visible_state(browser)['clock']
                        if isinstance(action, str) and action.startswith(('y', 'u', 'k', 'n', 'l', 'j', 'h', 'b')):
                            projectile = 'Magic Arrow' if expected in ('rank7-vamp26', 'rank6-adult27', 'rank6-white27', 'rank6-fiend27') else 'Cold Bolt'
                            if expected in ("rank7-pursuit26", "rank7-gate26", "rank7-pair26", "rank7-spent26", "rank7-fiend26", "rank7-lightning26", "rank7-bull26"):
                                projectile = "Lightning Bolt"
                            browser.click('css selector', f'[aria-label="Cast {projectile}"]')
                            wait_for(lambda: browser.script("return !document.querySelector('#target-cursor').hidden"), projectile)
                            keys(action + '\ue007')
                        else:
                            spell = {'A': 'Resist Acid', 'P': 'Heal Minor Wounds', 'S': 'Shield', 'F': 'Phase Door', 'R': 'Resist Fire'}.get(action)
                            browser.click('css selector', f'[aria-label="Cast {spell}"]' if spell
                                          else f'[data-action="{action}"]')
                        if (expected == 'rank5-gate27' and step == len(actions) - 2) or (expected == 'rank6-lure27' and step == 3):
                            wait_for(lambda: browser.script("return !document.querySelector('#story').hidden"), 'Surtur introduction')
                            assert browser.script("return document.querySelector('#story-text').textContent").startswith('As you attack Surtur')
                            browser.click('css selector', '#continue-story')
                        if expected == 'rank5-white27' and step == len(actions):
                            wait_for(lambda: browser.script("return document.activeElement.id === 'new-character'"), 'Old White Dragon')
                            message = browser.script("return document.querySelector('#message').textContent")
                            assert message.splitlines()[-2:] == ['The Old White Dragon tramples you!', 'Killed by an Old White Dragon'], message
                            print('PASS Firefox Old White Dragon pursuit and death')
                            return
                        if expected == 'rank5-gate27' and step == len(actions):
                            wait_for(lambda: browser.script("return document.activeElement.id === 'new-character'"), 'Surtur lightning')
                            message = browser.script("return document.querySelector('#message').textContent")
                            assert message.splitlines()[-2:] == ['Surtur calls lightning down on you!', 'Killed by The Demon Lord Surtur'], message
                            print('PASS Firefox Surtur introduction, gates and lightning death')
                            return
                        if expected == 'rank6-green27' and step == len(actions):
                            wait_for(lambda: browser.script("return !!document.querySelector('.level-up-choice:enabled')"), 'Level 6')
                            browser.click('css selector', '[aria-label="Learn Magic Arrow"]')

                        if expected == 'rank7-statue26' and step == len(actions):
                            wait_for(lambda: browser.script("return !!document.querySelector('.level-up-choice:enabled')"), 'Level 7')
                            browser.click('css selector', '[aria-label="Learn Lightning Bolt"]')
                        if expected == 'rank5-red27' and step == len(actions):
                            wait_for(lambda: browser.script("return !!document.querySelector('.level-up-choice:enabled')"), 'Level 5')
                            browser.click('css selector', '[aria-label="Learn Phase Door"]')
                        if expected == 'wolf9-win' and step == 41:
                            wait_for(lambda: browser.script("return !!document.querySelector('.level-up-choice:enabled')"), 'Level 4')
                            browser.click('css selector', '[aria-label="Learn Cold Bolt"]')
                        try:
                            wait_for(lambda: visible_state(browser)['clock'] != before and
                                     browser.script("return !document.querySelector('#save-character').disabled"), expected)
                        except TimeoutError as error:
                            message = browser.script("return document.querySelector('#message').textContent")
                            position = visible_state(browser)['position']
                            raise TimeoutError(f'{expected} action {action} at {position}, {before}. {message}') from error
                    if expected == 'rank6-armor27':
                        browser.click('css selector', '#bag .equipment-action')
                        wait_for(lambda: visible_state(browser)['clock'] == landing[1], 'Equip studded leather')
                    if expected in ("rank6-identify27", "rank6-sword27"):
                        sword = expected == "rank6-sword27"
                        browser.click('css selector', '#get-items')
                        wait_for(lambda: browser.script("return document.querySelector('#bag select')?.selectedOptions[0]?.text") ==
                                 ("Bastard Sword" if sword else "A Potion"), "Staff target")
                        browser.click('css selector', '[aria-label="Use Staff"]')
                        wait_for(lambda: visible_state(browser)["clock"] == landing[1], "Use staff")
                        if sword:
                            assert "Enchanted Bastard Sword" in visible_state(browser)["bag"]
                        else:
                            assert browser.script("return document.querySelector('#message').textContent") == "Potion of Lose Strength"
                    if expected == "rank6-pile27":
                        browser.click("css selector", "#get-items")
                        wait_for(lambda: "Small Meteoric Steel Shield" in visible_state(browser)["bag"], "Collect Fire Giant loot")
                    if expected == 'rank6-staff27':
                        browser.click('css selector', '#get-items')
                        wait_for(lambda: visible_state(browser)['bag'].startswith('Staff'), 'Collect staff')
                    if expected == 'rank6-shield27':
                        browser.click('css selector', '#take-free-hand')
                        wait_for(lambda: browser.script("return !!document.querySelector('#free-hand .equipment-action:enabled')"), 'Take iron shield')
                        browser.click('css selector', '#free-hand .equipment-action')
                        wait_for(lambda: visible_state(browser)['clock'] == landing[1], 'Equip iron shield')
                        assert 'Shield: Enchanted Large Iron Shield' in visible_state(browser)['equipment']
                    if expected == "rank7-plate26":
                        before_get = visible_state(browser)
                        browser.click("css selector", "#get-items")
                        wait_for(lambda: browser.script("return document.querySelector('#message').textContent") ==
                                 "It's too heavy for your Small Pack", "Plate armor weight refusal")
                        browser.click("css selector", '[aria-label="Unequip Normal Suit of Studded Leather Armor"]')
                        wait_for(lambda: browser.script("return document.querySelector('#message').textContent") ==
                                 "Your Episode Two bag cannot hold that equipment.", "Leather armor weight refusal")
                        assert visible_state(browser) == before_get
                    if expected == 'rank6-iron27':
                        before_get = visible_state(browser)
                        browser.click('css selector', '#get-items')
                        wait_for(lambda: browser.script("return document.querySelector('#message').textContent") ==
                                 "There's no room in your Small Pack", 'Pack capacity refusal')
                        assert visible_state(browser) == before_get
                    if expected == 'rank5-mail27':
                        browser.click('css selector', '#get-items')
                        wait_for(lambda: browser.script("return !!document.querySelector('#bag .equipment-action:enabled')"), 'Get chain mail')
                        browser.click('css selector', '#bag .equipment-action')
                        wait_for(lambda: visible_state(browser)['clock'] == landing[1], 'Equip chain mail')
                        worn = visible_state(browser)
                        assert 'Armor: Cursed Suit of Chain Mail' in worn['equipment']
                        browser.click('css selector', '[aria-label="Unequip Cursed Suit of Chain Mail"]')
                        wait_for(lambda: browser.script("return document.querySelector('#message').textContent") ==
                                 "It's cursed! You can't move it!", 'Cursed armor refusal')
                        assert visible_state(browser) == worn
                    if expected == 'rank5-book27':
                        browser.click('css selector', '#get-items')
                        wait_for(lambda: browser.script("return !!document.querySelector('#bag .use-item:enabled')"), 'Get spellbook')
                        browser.click('css selector', '#bag .use-item')
                        wait_for(lambda: visible_state(browser)['clock'] == landing[1], 'Read spellbook')
                        assert browser.script("return document.querySelector('#message').textContent") == 'You learn the spell of Resist Fire'
                    state = visible_state(browser)
                    assert (state['level'], state['clock'], state['health'], state['mana'], state['progress']) == (
                        *landing, f'Character level {rank} · {xp} XP'), state
                    if expected == 'rank5-glyph27':
                        assert state['position'] == 'Column 53, row 58', state
                    if expected == 'rank5-withdraw27':
                        assert state['position'] == 'Column 15, row 33', state
                    if expected == 'rank5-search27':
                        assert state['position'] == 'Column 23, row 24', state
                    if expected == 'rank5-blade27':
                        assert state['position'] == 'Column 32, row 21', state
                    if expected == 'rank5-elemental27':
                        assert state['position'] == 'Column 32, row 22', state
                    if expected == 'rank5-center27':
                        assert state['position'] == 'Column 32, row 30', state
                    if expected == 'rank5-dust27':
                        assert state['position'] == 'Column 27, row 14', state
                    if expected == 'rank5-north27':
                        assert state['position'] == 'Column 33, row 14', state
                    if expected == 'rank5-northwest27':
                        assert state['position'] == 'Column 5, row 41', state
                    if expected == 'rank5-trap27':
                        assert state['position'] == 'Column 35, row 54', state
                    if expected == 'rank5-acid27':
                        assert state['position'] == 'Column 26, row 55', state
                    if expected == 'rank5-fire27':
                        assert state['position'] == 'Column 52, row 59', state
                    if expected == 'rank5-giant27':
                        assert state['position'] == 'Column 52, row 60', state
                    if expected == 'rank5-escape27':
                        assert state['position'] == 'Column 53, row 53', state
                    if expected == 'rank5-phase27':
                        assert state['position'] == 'Column 52, row 52', state
                    if expected == 'rank4-24':
                        assert 'You fall through a trap door!' in browser.script("return document.querySelector('#message').textContent")
                    if expected == 'wolf9-win':
                        assert state['position'] == 'Column 26, row 54' and 'Cold Bolt' in state['spells'], state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), state
                if expected == 'statue7':
                    actions = [6, 5, 5, 5] + [42] * 8 + list('77888PPPP8PPP88PP8P8')
                    actions += [8, 8] + [7] * 14 + [6] * 16 + [5] * 3 + [10]
                    for step, action in enumerate(actions, 1):
                        before = visible_state(browser)['clock']
                        selector = ('[aria-label="Cast Heal Minor Wounds"]' if action == 'P'
                                    else f'[data-action="{action}"]')
                        browser.click('css selector', selector)
                        wait_for(lambda: visible_state(browser)['clock'] != before and
                                 browser.script("return !document.querySelector('#save-character').disabled"), f'Statue route {step}')
                        if step == 32:
                            state = visible_state(browser)
                            assert (state['progress'], state['health'], state['clock']) == (
                                'Character level 3 · 89 XP', 'Health 20/25', 'Clock 42401'), state
                            assert browser.script("return document.querySelector('#message').textContent").endswith(
                                'The Animated Wooden Statue is dead!')
                    state = visible_state(browser)
                    assert (state['level'], state['clock'], state['health'], state['mana']) == (
                        'Level 8', 'Clock 43301', 'Health 22/25', 'Mana 2/12'), state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), state
                if expected == 'six72':
                    actions = ([42] * 11 + ['acid'] * 5 + [5, 5] + [3] * 27 + [1] + [3] * 13 +
                               [1] * 5 + [7] * 15 + [8] + [7] * 6 + [5] * 3 + [10])
                    for action in actions:
                        before = visible_state(browser)['clock']
                        selector = ('[aria-label="Cast Resist Acid"]' if action == 'acid'
                                    else f'[data-action="{action}"]')
                        browser.click('css selector', selector)
                        wait_for(lambda: visible_state(browser)['clock'] != before and
                                 browser.script("return !document.querySelector('#save-character').disabled"), f'Level 6 approach {action} at {before}')
                    state = visible_state(browser)
                    assert (state['level'], state['clock'], state['health'], state['mana'], state['progress']) == (
                        'Level 6', 'Clock 35826', 'Health 25/25', 'Mana 12/12', 'Character level 3 · 72 XP'), state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), state
                if expected in ('goblin4', 'return5'):
                    spells = {'H': 'Shield', 'P': 'Heal Minor Wounds'}
                    actions = 'HP5555555P55P55P55P511P1111P111' if expected == 'goblin4' else [*'PP11111118111', 10]
                    for action in actions:
                        before = visible_state(browser)['clock']
                        selector = (f'[aria-label="Cast {spells[action]}"]' if action in spells
                                    else f'[data-action="{action}"]')
                        browser.click('css selector', selector)
                        wait_for(lambda: visible_state(browser)['clock'] != before and
                                 browser.script("return !document.querySelector('#save-character').disabled"), expected)
                    state = visible_state(browser)
                    if expected == 'return5':
                        assert (state['level'], state['clock'], state['health'], state['mana'], state['position']) == (
                            'Level 5', 'Clock 27126', 'Health 24/25', 'Mana 2/12', 'Column 9, row 57'), state
                    else:
                        assert (state['clock'], state['health'], state['mana'], state['position'], state['progress']) == (
                            'Clock 26726', 'Health 11/25', 'Mana 4/12', 'Column 24, row 53', 'Character level 3 · 72 XP'), state
                        assert browser.script("return document.querySelector('#message').textContent").endswith('The Goblin Fighter is dead!')
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), state
                if expected in ('snake4', 'viper4', 'wolf4', 'south4', 'door4', 'ant5', 'ant5-death'):
                    lethal = expected == 'ant5-death'
                    snake_room = expected in ('snake4', 'viper4')
                    if expected == 'door4':
                        actions = [9, 5, 5, 5, 4, 42, 42, 42, 5, 1, 42] + [5] * 12
                    elif expected in ('wolf4', 'south4') or snake_room:
                        searches = {'wolf4': 13, 'south4': 11}.get(expected, 0)
                        actions = [9] + [42] * searches + [5, 5, 5, 4, 42, 42, 42, 5]
                        if snake_room:
                            actions += [5] + [7 if expected == 'snake4' else 6] * 4
                        else:
                            actions += [5] * 3 if expected == 'wolf4' else [42] + [5] * 7
                    else:
                        steps = '67677777777444477777777777777787777555' + ('1111' if lethal else '')
                        actions = [42] * (6 if lethal else 3) + list(map(int, steps))
                    for index, action in enumerate(actions):
                        before = visible_state(browser)['clock']
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: visible_state(browser)['clock'] != before and
                                 browser.script("return !document.querySelector('#new-character').disabled"), expected)
                        if expected == 'wolf4' and index in (len(actions) - 3, len(actions) - 2):
                            state = visible_state(browser)
                            assert (state['clock'], state['health']) == (
                                ('Clock 32426', 'Health 14/18') if index == len(actions) - 3 else
                                ('Clock 32476', 'Health 5/18')), state
                        if snake_room and len(actions) - index == 2:
                            state = visible_state(browser)
                            hp, xp = (4, 33) if expected == 'snake4' else (1, 35)
                            assert (state['clock'], state['position'], state['health'], state['progress']) == (
                                'Clock 24751', 'Column 24, row 48', f'Health {hp}/18', f'Character level 2 · {xp} XP'), state
                    state = visible_state(browser)
                    message = browser.script("return document.querySelector('#message').textContent")
                    if expected == 'door4':
                        assert (state['clock'], state['health'], state['progress']) == (
                            'Clock 25301', 'Health 7/18', 'Character level 2 · 45 XP'), state
                        browser.click('css selector', '[data-action="5"]')
                        wait_for(lambda: visible_state(browser)['clock'] == 'Clock 25351' and
                                 browser.script("return !document.querySelector('#new-character').disabled"), 'Viper')
                        browser.click('css selector', '[data-action="5"]')
                        wait_for(lambda: browser.script("return !!document.querySelector('.level-up-choice:enabled')"), 'Level 3')
                        assert browser.script("return document.querySelector('#save-character').disabled")
                        browser.click('css selector', '[aria-label="Learn Shield"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Shield')
                        state = visible_state(browser)
                        assert (state['clock'], state['position'], state['health'], state['progress']) == (
                            'Clock 25401', 'Column 24, row 46', 'Health 14/25', 'Character level 3 · 50 XP'), state
                        assert 'Shield' in state['spells']
                        browser.click('css selector', '#save-character')
                        return browser.download(set()), state
                    if expected == 'south4':
                        assert (state['clock'], state['position'], state['health'], state['progress']) == (
                            'Clock 31401', 'Column 24, row 54', 'Health 1/18', 'Character level 2 · 30 XP'), state
                        browser.click('css selector', '#save-character')
                        return browser.download(set()), state
                    if expected == 'wolf4':
                        assert state['clock'] == 'Clock 32526' and message.endswith('Killed by a Gray Wolf'), (state, message)
                        return
                    if snake_room:
                        assert state['clock'] == 'Clock 24801' and message.endswith('Killed by a Large Snake'), (state, message)
                        return
                    if lethal:
                        assert state['clock'] == 'Clock 12351' and message.endswith('Killed by a Giant Red Ant'), message
                        return
                    assert (state['clock'], state['position'], state['health'], state['progress']) == (
                        'Clock 10426', 'Column 29, row 53', 'Health 11/18', 'Character level 2 · 20 XP'), state
                    assert message.splitlines() == ['You hit the Giant Red Ant!', 'The Giant Red Ant is dead!'], message
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), state
                wraith = expected == 'wraith5'
                if not wraith:
                    assert visible_state(browser) == expected
                if not wraith and (expected['level'], expected['clock']) == ('Level 5', 'Clock 10426'):
                    for action in 'h233343333333333333335555577777777777767777773333h3h3333h3h33h333h3h3h33':
                        before = visible_state(browser)['clock']
                        selector = '[aria-label="Cast Heal Minor Wounds"]' if action == 'h' else f'[data-action="{action}"]'
                        browser.click('css selector', selector)
                        wait_for(lambda: visible_state(browser)['clock'] != before and
                                 browser.script("return !document.querySelector('#save-character').disabled"), 'Bandit')
                    state = visible_state(browser)
                    assert (state['clock'], state['position'], state['health'], state['mana'], state['progress']) == (
                        'Clock 12901', 'Column 32, row 59', 'Health 4/18', 'Mana 0/9', 'Character level 2 · 30 XP'), state
                    assert browser.script("return document.querySelector('#message').textContent").endswith('The Bandit is dead!')
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), state
                if not wraith and (expected['level'], expected['clock']) == ('Level 5', 'Clock 12901'):
                    for day in range(1, 15):
                        browser.click('css selector', '[data-action="42"]')
                        wait_for(lambda: visible_state(browser)['clock'] == f'Clock {12901 + 600 * day}' and
                                 browser.script("return !document.querySelector('#save-character').disabled"), 'Recover after Bandit')
                    assert visible_state(browser)['health'] == 'Health 18/18'
                    for action in [7] * 11 + [42] + [7] * 12 + [1, 1, 9]:
                        before = visible_state(browser)['clock']
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: visible_state(browser)['clock'] != before and
                                 browser.script("return !document.querySelector('#save-character').disabled"), 'West stairs')
                    state = visible_state(browser)
                    assert (state['level'], state['clock'], state['progress']) == (
                        'Level 4', 'Clock 22576', 'Character level 2 · 30 XP'), state
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), state
                if not wraith and (expected['level'], expected['clock']) == ('Level 4', 'Clock 22576'):
                    browser.click('css selector', '[data-action="10"]')
                    wait_for(lambda: visible_state(browser)['clock'] == 'Clock 22601' and
                             browser.script("return !document.querySelector('#save-character').disabled"), 'Return to Level 5')
                    state = visible_state(browser)
                    assert (state['level'], state['position'], state['progress']) == (
                        'Level 5', 'Column 9, row 57', 'Character level 2 · 30 XP'), state
                    print('PASS Firefox Level 5 return after restart')
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), state
                if not wraith and (expected['level'], expected['clock']) == ('Level 5', 'Clock 27126'):
                    assert expected['progress'] == 'Character level 3 · 72 XP'
                    print('PASS Firefox poisoned return and restart', expected)
                    return
                if not wraith and (expected['level'], expected['clock']) == ('Level 5', 'Clock 22601'):
                    browser.click('css selector', '[data-action="9"]')
                    wait_for(lambda: visible_state(browser)['clock'] == 'Clock 22626', 'Revisit cached Level 4')
                    assert visible_state(browser)['level'] == 'Level 4'
                    return
                if wraith or (expected['level'], expected['clock']) == ('Level 5', 'Clock 7576') and 'Heal Minor Wounds' in expected['spells']:
                    steps = '676777777778888888887777778811' + ('1111' if wraith else '')
                    for action in [42] * (9 if wraith else 6) + list(map(int, steps)):
                        before = visible_state(browser)['clock']
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: visible_state(browser)['clock'] != before and
                                 browser.script("return !document.querySelector('#new-character').disabled"), 'Berserker')
                        state = visible_state(browser)
                        message = browser.script("return document.querySelector('#message').textContent")
                        if state['clock'] == 'Clock 13826':
                            assert 'You lose  Mana' in message and state['mana'] == 'Mana 8/9', state
                        if state['clock'] == 'Clock 13876':
                            assert 'You feel stupider!' in message and state['health'] == 'Health 7/18', state
                    end = ('Clock 13926', 'Column 28, row 35') if wraith else ('Clock 12001', 'Column 28, row 38')
                    assert (state['clock'], state['position']) == end, state
                    assert message.splitlines() == ([
                        'You miss the Pale Wraith by a league!',
                        'The Berserker attacks you 2 times and hits you 2 times!', 'Killed by a Berserker'] if wraith else [
                        'The Berserker parries your strike.',
                        'The Berserker attacks you 2 times and hits you 1 time!', 'Killed by a Berserker']), message
                    print('PASS Firefox Level 5 Berserker', end)
                    return
                if (expected['level'], expected['clock']) == ('Level 5', 'Clock 7626') and 'Phase Door' in expected['spells']:
                    tiles = """return [[57,41],[56,47],[55,35]].map(([x,y]) =>
                        Array.from(document.querySelector('#scene').getContext('2d').getImageData(x*32,y*32,32,32).data))"""
                    before = browser.script(tiles)
                    origin = 0
                    for i, (x, y, destination) in enumerate([(56, 47, 1), (57, 41, 0), (55, 35, 2)], 1):
                        browser.click('css selector', '[aria-label="Cast Phase Door"]')
                        wait_for(lambda: visible_state(browser)['clock'] == f'Clock {7626 + i * 50}' and
                                 browser.script("return !document.querySelector('#save-character').disabled"), 'Repeat Phase Door')
                        after = browser.script(tiles)
                        assert after[origin] != before[origin], (x, y, 'stale origin tile')
                        assert after[destination] != before[destination], (x, y, 'stale destination tile')
                        before, origin = after, destination
                        state = visible_state(browser)
                        assert (state['position'], state['mana']) == (f'Column {x}, row {y}', f'Mana {8-i}/9'), state
                    print('PASS Firefox repeated Phase Door after restart')
                    return
                if (expected['level'], expected['clock']) == ('Level 5', 'Clock 7626') and 'Shield' in expected['spells']:
                    for day in range(1, 13):
                        browser.click('css selector', '[data-action="42"]')
                        wait_for(lambda: visible_state(browser)['clock'] == f'Clock {7626 + day*600}' and
                                 browser.script("return !document.querySelector('#save-character').disabled"), 'Search with Shield')
                        message = browser.script("return document.querySelector('#message').textContent")
                        assert ('You feel less protected!' in message) == (day == 12), (day, message)
                    assert visible_state(browser)['health'] == 'Health 18/18'
                    print('PASS Firefox Shield expiry after restart')
                    return
                if (expected["level"], expected["position"], expected["clock"]) == ("Level 26", "Column 6, row 20", "Clock 65326"):
                    browser.click('css selector', '[aria-label="Cast Heal Minor Wounds"]')
                    wait_for(lambda: visible_state(browser)['clock'] == 'Clock 65376', 'Water Elemental pursuit')
                    assert visible_state(browser)['health'] == 'Health 8/25'
                    browser.click('css selector', '[aria-label="Cast Shield"]')
                    wait_for(lambda: browser.script("return document.activeElement.id === 'new-character'"), 'Water Elemental attack')
                    message = browser.script("return document.querySelector('#message').textContent")
                    assert message.endswith('Killed by a Water Elemental'), message
                    print('PASS Firefox Water Elemental follows upstairs and attacks after restart')
                    return
                if (expected["level"], expected["position"], expected["clock"]) == ("Level 27", "Column 51, row 51", "Clock 67776"):
                    browser.click("css selector", '[data-action="7"]')
                    wait_for(lambda: visible_state(browser)["clock"] == "Clock 67801", "West of the fiend")
                    browser.click("css selector", '[data-action="7"]')
                    wait_for(lambda: browser.script("return document.activeElement.id === 'new-character'"), "Surtur attack")
                    message = browser.script("return document.querySelector('#message').textContent")
                    assert message.splitlines() == ["Surtur burns you!", "Killed by The Demon Lord Surtur"], message
                    print("PASS Firefox restart and Surtur fire death")
                    return
                if (expected["level"], expected["position"], expected["clock"]) == ("Level 27", "Column 45, row 33", "Clock 40751"):
                    browser.click("css selector", '[data-action="3"]')
                    wait_for(lambda: browser.script("return !document.querySelector('#story').hidden"), "Surtur introduction")
                    assert browser.script("return document.querySelector('#story-text').textContent").startswith("As you attack Surtur")
                    print("PASS Firefox Surtur introduction after restart")
                    return
                if (expected["level"], expected["position"], expected["clock"]) == ("Level 16", "Column 52, row 55", "Clock 20251"):
                    browser.click("css selector", '[data-action="2"]')
                    wait_for(lambda: browser.script("return document.activeElement.id === 'new-character'"), "Dragon attack")
                    message = browser.script("return document.querySelector('#message').textContent")
                    assert "You feel clumsier!" in message and message.endswith("Killed by an Old White Dragon"), message
                    print("PASS Firefox Wight drain, restart and Old White Dragon death")
                    return
                traces = {
                    'Clock 485805': ('escape', 21, 'Column 29, row 38'),
                    'Clock 829351': ('strike', 0, 'Column 30, row 18'),
                }
                if escape27:
                    traces['Clock 828305'] = ('phase', 0, 'Column 55, row 53')
                if expected['level'] == 'Level 27' and expected['clock'] in traces:
                    name, start, position = traces[expected['clock']]
                    assert expected['position'] == position
                    trace = Path(__file__).with_name('fixtures') / f'shade-{name}27.json.gz'
                    for turn in json.loads(gzip.decompress(trace.read_bytes()))[start:]:
                        if turn.get('spell') == 16:
                            browser.click('css selector', '[aria-label="Cast Lightning Bolt"]')
                            wait_for(lambda: browser.script("return !document.querySelector('#target-cursor').hidden"), 'Lightning Bolt')
                            continue
                        if 'target' in turn:
                            assert turn['target'] == {'x': 31, 'y': 10}
                            keys('b\ue007')
                        else:
                            selector = '[aria-label="Cast Phase Door"]' if 'spell' in turn else f'[data-action="{turn["action"]}"]'
                            browser.click('css selector', selector)
                        wait_for(lambda: visible_state(browser)['clock'] == f'Clock {turn["clock"]}' and
                                 browser.script("return !document.querySelector('#save-character').disabled"), 'Retreat from Surtur')
                        state = visible_state(browser)
                        assert (state['position'], state['health'], state['mana']) == (
                            f'Column {turn["x"]}, row {turn["y"]}', f'Health {turn["health"]}/36', f'Mana {turn["mana"]}/24'), state
                        if turn['messages']:
                            assert opening_snapshot(browser)['message'].splitlines() == turn['messages']
                    browser.click('css selector', '#save-character')
                    return browser.download(set()), state
                if (expected['level'], expected['clock']) == ('Level 27', 'Clock 829867'):
                    assert expected['position'] == 'Column 38, row 11'
                    print('PASS Firefox Level 27 Lightning Bolt against Surtur, escape and restart')
                    return
                if (expected['level'], expected['clock']) == ('Level 27', 'Clock 828305'):
                    for key in '77711':
                        before = visible_state(browser)['clock']
                        browser.click('css selector', f'[data-action="{key}"]')
                        wait_for(lambda: visible_state(browser)['clock'] != before, 'Dust Elemental melee')
                    message = opening_snapshot(browser)['message']
                    assert message.endswith('Killed by a Dust Elemental'), message
                    print('PASS Firefox Level 27 full recovery, restart and Dust Elemental melee')
                    return
                if (expected['level'], expected['clock']) == ('Level 27', 'Clock 317093'):
                    browser.click('css selector', '[data-action="80"]')
                    wait_for(lambda: visible_state(browser)['clock'] == 'Clock 484993' and
                             browser.script("return !document.querySelector('#save-character').disabled"), 'Spiked Devil interruption')
                    if escape27:
                        trace = Path(__file__).with_name('fixtures') / 'shade-escape27.json.gz'
                        for turn in json.loads(gzip.decompress(trace.read_bytes()))[:21]:
                            selector = '[aria-label="Cast Phase Door"]' if 'spell' in turn else f'[data-action="{turn["action"]}"]'
                            browser.click('css selector', selector)
                            wait_for(lambda: visible_state(browser)['clock'] == f'Clock {turn["clock"]}', 'Escape to the throne room')
                            state = visible_state(browser)
                            assert (state['position'], state['health'], state['mana']) == (
                                f'Column {turn["x"]}, row {turn["y"]}', f'Health {turn["health"]}/36', f'Mana {turn["mana"]}/24'), state
                        assert 'Surtur hits you!' in opening_snapshot(browser)['message']
                        browser.click('css selector', '#save-character')
                        return browser.download(set()), state
                    for tick, health in [(485043, 28), (485093, 2), (485143, 2)]:
                        browser.click('css selector', '[data-action="3"]')
                        wait_for(lambda: visible_state(browser)['clock'] == f'Clock {tick}', 'Spiked Devil melee')
                        assert visible_state(browser)['health'] == f'Health {health}/36'
                    assert 'The Spiked Devil opens a gate!' in browser.script("return document.querySelector('#message').textContent")
                    browser.click('css selector', '[data-action="3"]')
                    wait_for(lambda: browser.script("return document.activeElement.id === 'new-character'"), 'Spiked Devil attack')
                    message = browser.script("return document.querySelector('#message').textContent")
                    assert message.endswith('Killed by a Spiked Devil'), message
                    print('PASS Firefox trained Level 27 return, restart, interrupted rest and Spiked Devil gate')
                    return
                if (expected['level'], expected['clock']) == ('Level 26', 'Clock 316317'):
                    for action in [6]*4 + [7]*7 + [6]*3:
                        browser.click('css selector', f'[data-action="{action}"]')
                        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Bull-Man pursuit')
                    state = visible_state(browser)
                    assert (state['health'], state['clock']) == ('Health 22/36', 'Clock 316835'), state
                    browser.click('css selector', '[data-action="6"]')
                    wait_for(lambda: browser.script("return document.activeElement.id === 'new-character'"), 'White Dragon attack')
                    message = browser.script("return document.querySelector('#message').textContent")
                    assert message.endswith('Killed by a Very Old White Dragon'), message
                    print('PASS Firefox Level 26 interrupted rests, restart, Bull-Man and White Dragon melee')
                    return
                if expected['level'] in ('Level 4', 'Level 6', 'Level 7', 'Level 8', 'Level 9', 'Level 12', 'Level 13', 'Level 14', 'Level 15', 'Level 18', 'Level 19', 'Level 20', 'Level 22', 'Level 23', 'Level 24', 'Level 25', 'Level 26', 'Level 27'):
                    print('PASS Firefox reload', expected)
                    return
                # The real clock generates a different landing each run.
                for direction in range(1, 9):
                    browser.click('css selector', f'[data-action="{direction}"]')
                    wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled || "
                                                    "document.activeElement.id === 'new-character'"), 'Move after reload')
                    if browser.script("return document.activeElement.id === 'new-character'"):
                        raise AssertionError(browser.script("return document.querySelector('#message').textContent"))
                    current = visible_state(browser)
                    if current['position'] != expected['position']:
                        assert current['level'] == expected['level'] and current['clock'] != expected['clock']
                        break
                else:
                    raise AssertionError('No exit from the landing')
                print('PASS fresh Episode II Firefox descent, save, restart and movement', visible_state(browser))
            finally:
                browser.close()
        finally:
            server.terminate()


def descend_from_north(browser):
    browser.click('css selector', '#bag .use-item')
    wait_for(lambda: visible_state(browser)['clock'] == 'Clock 3551', 'Use healing potion')
    for action in [*map(int, '445555555113333221886666' + '5' * 16 + '77'), 10]:
        before = visible_state(browser)
        browser.click('css selector', f'[data-action="{action}"]')
        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled || "
                                        "document.activeElement.id === 'new-character'"), 'Spider passage')
        state = visible_state(browser)
        assert state['clock'] != before['clock'], (action, state, browser.script("return document.querySelector('#message').textContent"))
    assert state['level'] == 'Level 7' and state['clock'] == 'Clock 4651', state
    browser.click('css selector', '#save-character')
    return browser.download(set()), state


def check_north(package, output):
    path = output / 'shade-north6.sav'
    path.write_bytes(gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-north6.sav.gz').read_bytes()))
    seventh = run(package, output / 'north', (path, 'north6'))
    run(package, output / 'north-restart', seventh)


def descend_from_fifth(browser):
    previous = browser.script("return document.querySelector('#scene').toDataURL()")
    for action, level, tick in [(5, 5, 3126), (5, 5, 3151), (10, 6, 3176)]:
        browser.click('css selector', f'[data-action="{action}"]')
        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled || "
                                        "document.activeElement.id === 'new-character'"), 'Level 6 approach')
        message = browser.script("return document.querySelector('#message').textContent")
        state = visible_state(browser)
        assert state['level'] == f'Level {level}' and state['clock'] == f'Clock {tick}', (message, state)
        assert not browser.script("return document.activeElement.id === 'new-character'"), message
        assert not browser.script("return document.querySelector('#viewport').hidden"), message
    assert browser.script("return document.querySelector('#scene').toDataURL()") != previous, message
    browser.click('css selector', '#save-character')
    path = browser.download(set())
    print('Level 6 download', hashlib.sha256(path.read_bytes()).hexdigest())
    return path, state


def descend_from_shade(browser):
    for action, level, clock in [(1, 3, 2976), (10, 4, 3001)]:
        browser.click('css selector', f'[data-action="{action}"]')
        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Finish stair move')
        state = visible_state(browser)
        assert state['level'] == f'Level {level}' and state['clock'] == f'Clock {clock}', state
    browser.click('css selector', '#save-character')
    path = browser.download(set())
    print('Level 4 generated on the system clock', state, hashlib.sha256(path.read_bytes()).hexdigest())
    return path, state


def check_southeast(package, output):
    path = output / 'shade-turn6.sav'
    path.write_bytes(gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-turn6.sav.gz').read_bytes()))
    moved = run(package, output / 'southeast', (path, 'shade-turn6'))
    run(package, output / 'southeast-restart', moved)
    exited = run(package, output / 'south6', (path, 'shade-exit6'))
    run(package, output / 'south6-restart', exited)


def descend_from_seventh(browser):
    # Search in the cleared passage to recover before crossing the diagonal hall.
    route = '3' * 15 + '2' + '3' * 10 + '22211' + '8' * 13 + '7' + '666' + '7' * 7
    tick = 5301
    for action in [42] * 6 + list(map(int, route)) + [10]:
        browser.click('css selector', f'[data-action="{action}"]')
        tick += 600 if action == 42 else 25
        wait_for(lambda: browser.script("return !document.querySelector('#new-character').disabled"),
                 f'Level 7 action {action} at {tick}')
        state = visible_state(browser)
        message = browser.script("return document.querySelector('#message').textContent")
        assert state['clock'] == f'Clock {tick}', (action, state, message)
        assert not browser.script("return document.querySelector('#save-character').disabled"), (state, message)
        if tick == 10276:
            assert state['position'] == 'Column 25, row 43' and state['health'] == 'Health 11/11', state
    state = visible_state(browser)
    assert state['level'] == 'Level 8' and state['clock'] == 'Clock 10301', state
    browser.click('css selector', '#save-character')
    return browser.download(set()), state


def check_search(package, output):
    recorded = output / 'shade-corridor8.sav'
    recorded.write_bytes(gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-corridor8.sav.gz').read_bytes()))
    run(package, output / 'bat', (recorded, 'bat8'))
    eighth = run(package, output / 'recorded', (recorded, 'recorded8'))
    run(package, output / 'recorded-restart', eighth)
    path = output / 'shade-search7.sav'
    path.write_bytes(gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-search7.sav.gz').read_bytes()))
    through = run(package, output / 'search', (path, 'search7'))
    run(package, output / 'search-restart', through)
    eighth = run(package, output / 'corridor', (through[0], 'corridor7'))
    run(package, output / 'eighth-restart', eighth)


def check_south(package, output):
    for name in ('south9', 'tile9'):
        recorded = output / f'shade-{name}.sav'
        fixture = Path(__file__).with_name('fixtures') / f'shade-{name}.sav.gz'
        recorded.write_bytes(gzip.decompress(fixture.read_bytes()))
        saved = run(package, output / name, (recorded, name))
        run(package, output / f'{name}-restart', saved)
    corridor = run(package, output / 'corridor9', (output / 'shade-tile9.sav', 'corridor9'))
    run(package, output / 'corridor9-restart', corridor)
    door = run(package, output / 'door9', (corridor[0], 'door9'))
    run(package, output / 'door9-restart', door)
    path = output / 'shade-south8.sav'
    path.write_bytes(gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-south8.sav.gz').read_bytes()))
    ninth = run(package, output / 'south', (path, 'south8'))
    run(package, output / 'ninth-restart', ninth)


def check_landing(package, output):
    lit = output / 'shade-lit3.sav'
    lit.write_bytes(gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-lit3.sav.gz').read_bytes()))
    run(package, output / 'lit3', (lit, 'lit3'))
    check_south(package, output)
    check_search(package, output)
    check_north(package, output)
    check_southeast(package, output)
    fifth = output / 'shade-render5.sav'
    fifth.write_bytes(gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-render5.sav.gz').read_bytes()))
    sixth = run(package, output / 'fifth', (fifth, 'shade-render5'))
    run(package, output / 'sixth', sixth)
    path = output / 'shade3.sav'
    fixture = Path(__file__).with_name('fixtures') / 'fresh-shade3.sav.gz'
    path.write_bytes(gzip.decompress(fixture.read_bytes()))
    assert hashlib.sha256(path.read_bytes()).hexdigest() == 'f3b15de088a94f9d8a8992e9ebe310e9b181ba94482da5820dad5b3bb3d15ae3'
    fourth = run(package, output / 'descent', (path, None))
    run(package, output / 'fourth', fourth)


def check_rungnir(browser):
    for action in '55465543333343333333':
        browser.click('css selector', f'[data-action="{action}"]')
        wait_for(lambda: browser.script("return !document.querySelector('#new-character').disabled"), 'Move')
    assert visible_state(browser)['position'] == 'Column 27, row 15'
    browser.click('css selector', '[data-action="3"]')
    wait_for(lambda: browser.script("return document.activeElement.id === 'continue-story'"), 'Rungnir speech')
    assert 'Rungnir snorts' in browser.script("return document.querySelector('#story-text').textContent")
    browser.click('css selector', '#continue-story')
    wait_for(lambda: browser.script("return document.activeElement.id === 'new-character'"), 'Death')
    state = visible_state(browser)
    assert (state['clock'], state['health']) == ('Clock 34905', 'Health -21/17')
    assert browser.script("return document.querySelector('#message').textContent").splitlines() == [
        'Rungnir blocks your attack!', 'Rungnir throws a boulder at you and hits!',
        'Rungnir hits you!', 'Killed by Rungnir, The Stone Giant King']


def check_import_pursuit(browser, returning=False):
    state = visible_state(browser)
    tick = 38175 if returning else 37425
    assert (state['level'], state['position'], state['clock']) == ('Level 23', 'Column 27, row 55', f'Clock {tick}')
    actions = [9, 10, 7, 7, 7, 7] if returning else ['Resist Acid']*4 + [7]*10 + ['Heal Minor Wounds'] + [3]*10
    for step, action in enumerate(actions):
        spell = isinstance(action, str)
        selector = f'[aria-label="Cast {action}"]' if spell else f'[data-action="{action}"]'
        browser.click('css selector', selector)
        tick += 50 if spell or (returning and step == 5) else 25
        wait_for(lambda: browser.script("return !document.querySelector('#new-character').disabled"), str(action))
        state = visible_state(browser)
        message = browser.script("return document.querySelector('#message').textContent")
        assert state['clock'] == f'Clock {tick}', (state, message)
        assert state['level'] == ('Level 22' if action == 9 else 'Level 23')
    if returning:
        assert state['health'] == 'Health 0/17'
        assert message.splitlines() == ['The Ice Devil ignores your puny attack.', 'The Ice Devil freezes you!',
                                        'Killed by an Ice Devil'], message
        assert browser.script("return document.activeElement.id === 'new-character'")
        print('PASS prepared import, cached Level 23 return and Ice Devil death')
        return
    assert (state['position'], state['health'], state['mana']) == ('Column 27, row 55', 'Health 17/17', 'Mana 7/9')
    browser.click('css selector', '#save-character')
    return browser.download(set()), ('import-return23', state)


def visible_state(browser):
    return browser.script("""return Object.fromEntries(['level','health','mana','progress','position','clock','bag','equipment','spells']
        .map(id=>[id,document.getElementById(id).textContent]))""")


def opening_snapshot(browser):
    return browser.script("""return Object.fromEntries(['level','health','mana','position','clock','message']
        .map(id=>[id,document.getElementById(id).textContent]))""")


def play(browser, base, returned_keep=False):
    def click(selector):
        browser.click('css selector', selector)

    browser.command('WebDriver:Navigate', {'url': base + '/episode-two.html'})
    attributes = [60, 60, 60, 50]
    for index, value in enumerate(attributes, 1):
        field = browser.element('css selector', f'.attributes label:nth-child({index}) input')
        browser.command('WebDriver:ElementClear', {'id': field})
        browser.command('WebDriver:ElementSendKeys', {'id': field, 'text': str(value)})
    assert browser.script("return [...document.querySelectorAll('.attributes input')].map(e=>e.valueAsNumber)") == attributes
    print(json.dumps(dict(firefox=browser.version, attributes=attributes)), flush=True)
    click('#begin')
    wait_for(lambda: browser.script("return !document.querySelector('#begin').disabled"), 'Character creation')
    print(opening_snapshot(browser), flush=True)
    assert opening_snapshot(browser)['level'] == 'Level 0'
    if returned_keep:
        stairs = '15' + '5115' + '515' + '15' * 3
        for key in '1111111877888881111111111' + stairs + KEEP_APPROACH:
            before = opening_snapshot(browser)
            click(f'[data-action="{key}"]')
            wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Return from stairs')
            assert opening_snapshot(browser)['clock'] != before['clock'], opening_snapshot(browser)
        click('[data-action="7"]')
        for label in ('Next page', 'Done'):
            wait_for(lambda: browser.script("return document.activeElement.id === 'continue-story' && document.activeElement.textContent") == label, label)
            click('#continue-story')
        wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled"), 'Close keep')
        assert opening_snapshot(browser)['position'] == 'Column 27, row 23' and opening_snapshot(browser)['clock'] == 'Clock 1651'
        click('#save-character')
        return browser.download(set()), visible_state(browser)
    click('#character-stats summary')
    click('#rename')
    browser.command('WebDriver:ElementSendKeys', {
        'id': browser.element('css selector', '#name-input'), 'text': 'Éira'})
    click('#name-dialog [value=apply]')
    wait_for(lambda: browser.script("return document.querySelector('#character-name').textContent") == 'Éira', 'Rename')
    click('#character-stats summary')
    path, state = walk_to_shade(browser)
    assert path.read_bytes()[256:261] == b'\xc9ira\0'
    return path, state


def walk_to_shade(browser):
    previous = set()
    for level, actions in [(1, [1]*7+[8,7,7]+[8]*5+[1]*10), (2, [8]*15+[7]+[8]*23+[1]),
                           (2, [1]*19+[7]*9), (3, [3]*9+[5]*10+[7]*3+[1,10])]:
        for action in actions:
            if action == 10:
                browser.click('css selector', '#save-character')
                stairs = browser.download(previous).rename(browser.directory / 'before-level3.sav')
                previous.add(stairs)
                print(stairs.name, stairs.stat().st_size, hashlib.sha256(stairs.read_bytes()).hexdigest(), flush=True)
            before = opening_snapshot(browser)
            browser.click('css selector', f'[data-action="{action}"]')
            wait_for(lambda: browser.script("return !document.querySelector('#save-character').disabled || !document.querySelector('#story').hidden"), 'Finish move')
            after = opening_snapshot(browser)
            print(action, after, flush=True)
            assert after['clock'] != before['clock'] or after['level'] != before['level'], after
        assert after['level'] == f'Level {level}'
        if actions[-1] == 7:
            browser.click('css selector', '#continue-story')
    browser.click('css selector', '#save-character')
    path = browser.download(previous)
    print(path.name, path.stat().st_size, hashlib.sha256(path.read_bytes()).hexdigest())
    return path, visible_state(browser)



def return_helm(package, output, source, fixtures, *, current=False):
    steps = [
        (25, 'rprprp24p44449', 156645, 36, 44),
        (24, 'ppp6666669', 156970, 36, 41),
        (23, 'p5p9', 157120, 36, 39),
        (22, '224pp9', 157320, 36, 37),
        (21, '44p5559', 157520, 36, 36),
        (20, 'p2p2p11p9', 157845, 36, 32),
        (19, 'rp4rr3p6668869', 158320, 32, 36),
        (18, 'h4566pp76673769', 158770, 36, 33),
        (17, '11pp29', 158970, 36, 31),
        (16, 'pp69', 159120, 36, 29),
        (15, 'rp32rp333p9', 159520, 36, 30),
        (14, 'pprppp8ppp67848589', 160195, 36, 24),
        (13, 'rrhpp7php11p1119', 160820, 36, 21),
        (12, 'pprp67p69', 161170, 36, 16),
        (11, '19', 161220, 36, 16),
        (10, '119', 161295, 36, 16),
        (9, '2pp6pp559', 161620, 36, 12),
        (8, '8877rpp79', 161920, 36, 12),
        (7, 'pprp6r84848484p49', 162495, 36, 12),
        (6, '55pppppr79', 162895, 36, 9),
        (5, 'rp679', 163070, 36, 10),
        (4, 'rpp6hp6rprp88679', 163695, 35, 10),
        (3, '4pp7rp69', 163995, 36, 9),
    ] if current else [
        (25, '2pp43ppp3334443pppp9', 156845, 39, 33),
        (24, 'rpph7688679', 157220, 39, 30),
        (23, '11118122222pp6p9', 157695, 39, 27),
        (22, 'p1pp9', 157895, 39, 19),
        (21, '44p555639', 158145, 39, 18),
        (20, 'rp2pp119', 158445, 39, 17),
        (19, 'ppp445r333p4p9', 158945, 24, 14),
        (18, 'hpph67rprpp777777rp39', 159745, 39, 12),
        (17, '11rrr1pp2229', 160170, 39, 16),
        (16, 'p2pp579', 160420, 39, 13),
        (15, 'ppp34p3p3pp4rp5669', 161095, 39, 7),
        (14, 'pphh88889', 161420, 38, 3),
        (13, 'rpphpprrrrp1119', 162070, 39, 7),
        (12, 'p6hp7p6688769', 162495, 39, 2),
        (11, '19', 162545, 39, 2),
        (10, '119', 162620, 39, 2),
        (9, 'p5p6rpp9', 162945, 39, 0),
        (8, '8rrpp887779', 163320, 39, 2),
        (7, 'p77r7rw7779', 163695, 39, 5),
        (6, '55prrpp79', 164045, 39, 6),
        (5, 'rp79', 164195, 39, 7),
        (4, '4p88p6p5p6p9', 164620, 39, 2),
        (3, '6p119', 164770, 39, 1),
        (2, 'rn1rrrpp8prrrppwwl777779', 165770, 28, 29),
    ]
    for level, sequence, tick, health, mana in steps:
        max_health = 44 if level <= 2 else 36 if current else 39
        saved = run(package, output / f'up{level}', (source, ('helm-ascent', level, sequence, tick, health, mana, max_health)))
        source = saved[0]
        if current and level in (19, 14, 3):
            assert source.read_bytes() == gzip.decompress((fixtures / f'shade-return6{level:02d}.sav.gz').read_bytes())
        if not current and level in (25, 20, 17, 15, 5, 3, 2):
            assert source.read_bytes() == gzip.decompress((fixtures / f'shade-helm6{level:02d}.sav.gz').read_bytes())
        run(package, output / f'restart{level}', saved)
        print('PASS Firefox Helm return', level, hashlib.sha256(source.read_bytes()).hexdigest(), flush=True)
    return source


def visit_keep(package, output, source, fixtures, *, current=False):
    back = ''.join(str((int(key) + 3) % 8 + 1) for key in reversed(RETURN_CORRIDOR + KEEP_APPROACH))
    # Step around the wolf, visit the shade, then step away and return with the Helm.
    ending = 'e7' + back + '111812' + '1' * 13 + '7' * 9 + '3f'
    stages = [
        ('stairs', 2, '2rp8rhp9', 164320, 25),
        ('corridor', 1, '533355d555555', 164670, 26),
        ('town', 0, RETURN_CORRIDOR, 166620, 29),
        ('keep', 0, KEEP_APPROACH + 'k', 167270, 30),
        ('ending', 2, ending, 170670, 36),
    ] if current else [
        ('corridor', 1, '533355d555555', 166120, 28),
        ('town', 0, RETURN_CORRIDOR, 168070, 32),
        ('keep', 0, KEEP_APPROACH + 'k', 168720, 33),
        ('ending', 2, ending, 172120, 32),
    ]
    mana, max_health = (10, 36) if current else (29, 44)
    for stage, level, sequence, tick, health in stages:
        saved = run(package, output / stage, (source, ('helm-ascent', level, sequence, tick, health, mana, max_health)))
        source = saved[0]
        if not current or stage == 'ending':
            fixture = 'shade-ending603.sav.gz' if current else {
                'keep': 'shade-keep625.sav.gz', 'ending': 'shade-ending726.sav.gz'
            }.get(stage, f'shade-helm60{level}.sav.gz')
            assert source.read_bytes() == gzip.decompress((fixtures / fixture).read_bytes())
        run(package, output / f'restart-{stage}', saved)
        print('PASS Firefox Helm', stage, hashlib.sha256(source.read_bytes()).hexdigest(), flush=True)
    return source


def landing_to_helm(package, output, source, fixtures):
    # Only the first input comes from disk fixtures. Every subsequent input is a Firefox download.
    stages = (
        'ridge27 train27 westball27 upward27 pursuit26 back25 earn25 wight25 rank425 east425 giant425 '
        'wraith425 fire425 rank525 shield526 cross527 lure527 gates527 earth527 gas527 green527 '
        'blue527 rank627 bolt627 north627 escape627 vampire627 devil627 east627 safe627 fire627 '
        'phase627 volley627 pursuit627 wounded627 helm627 helm626'
    )
    saved = None
    for route in stages.split():
        # The level-up restart also casts Lightning Bolt and downloads the next save.
        request = saved if route == 'bolt627' else (source, route)
        saved = run(package, output / route, request)
        source = saved[0]
        name = {'pursuit26': 'cloak26', 'earn25': 'earned25', 'helm626': 'return626'}.get(route, route)
        expected = gzip.decompress((fixtures / f'shade-{name}.sav.gz').read_bytes())
        data = source.read_bytes()
        assert data == expected, (route, hashlib.sha256(data).hexdigest(), hashlib.sha256(expected).hexdigest())
        print('PASS Firefox', route, hashlib.sha256(data).hexdigest(), flush=True)
    return source


if __name__ == '__main__':
    package = Path(sys.argv[1]).resolve(strict=True)
    output = Path(sys.argv[2]).resolve()
    output.mkdir()
    if sys.argv[3:4] == ['--fresh-road5']:
        source = output / 'fresh-road5.sav'
        source.write_bytes(gzip.decompress(Path(__file__).with_name('fixtures').joinpath('fresh-road5.sav.gz').read_bytes()))
        saved = run(package, output / 'goblin', (source, 'fresh-road5'))
        run(package, output / 'restart', saved)
        sys.exit(0)
    if sys.argv[3:4] in (['--fresh-north4'], ['--fresh-stairs4']):
        source = output / 'fresh-north4.sav'
        source.write_bytes(gzip.decompress(Path(__file__).with_name('fixtures').joinpath('fresh-north4.sav.gz').read_bytes()))
        saved = run(package, output / 'road', (source, sys.argv[3][2:]))
        if sys.argv[3] == '--fresh-stairs4':
            fixture = Path(__file__).with_name('fixtures') / 'fresh-road4.sav.gz'
            assert saved[0].read_bytes() == gzip.decompress(fixture.read_bytes())
            run(package, output / 'restart', saved)
            stairs = run(package, output / 'stairs', (saved[0], 'fresh-road4'))
            run(package, output / 'restart-stairs', stairs)
        sys.exit(0)
    if sys.argv[3:4] == ['--diagnostic-import']:
        source = output / 'ending.sav'
        source.write_bytes(gzip.decompress(Path(__file__).with_name('fixtures').joinpath('diagnostic-ending-61ff2e9e.sav.gz').read_bytes()))
        landing = run(package, output / 'import', (source, 'diagnostic-import'))
        run(package, output / 'restart', landing)
        # The published game uses live time, so the recorded path needs its own map.
        floor = output / 'import3.sav'
        floor.write_bytes(gzip.decompress(Path(__file__).with_name('fixtures').joinpath('diagnostic-import3.sav.gz').read_bytes()))
        run(package, output / 'south', (floor, 'import-south3'))
        fourth = run(package, output / 'east', (floor, 'import-east3'))
        run(package, output / 'fourth', fourth)
        secret = output / 'secret4.sav'
        secret.write_bytes(gzip.decompress(Path(__file__).with_name('fixtures').joinpath('import4-secret.sav.gz').read_bytes()))
        run(package, output / 'secret', (secret, 'import-secret4'))
        sys.exit(0)
    if sys.argv[3:4] in (['--phase26'], ['--gas24'], ['--west24'], ['--rest23'], ['--debt22'], ['--glyph20'], ['--lightning19'], ['--wake18'], ['--wander16'], ['--bear15'], ['--cold14'], ['--thief13'], ['--rest11'], ['--slow11'], ['--slow9'], ['--book6'], ['--bat4'], ['--goblin5'], ['--thief6']):
        case = sys.argv[3][2:]
        fixture = {'phase26': 'shade-phase26', 'gas24': 'shade-gas24', 'west24': 'shade-west24', 'rest23': 'shade-rest23', 'debt22': 'shade-debt22', 'glyph20': 'shade-glyph20', 'lightning19': 'shade-lightning19', 'wake18': 'shade-wake18', 'wander16': 'shade-wander16', 'bear15': 'shade-bear15', 'cold14': 'shade-cold14', 'thief13': 'shade-thief13', 'rest11': 'shade-rest11', 'slow11': 'shade-slow11', 'slow9': 'shade-slow9', 'book6': 'shade-book6', 'goblin5': 'shade-decorated5', 'thief6': 'shade-west6', 'bat4': 'bat4'}[case]
        source = output / 'landing.sav'
        source.write_bytes(gzip.decompress(Path(__file__).with_name('fixtures').joinpath(f'{fixture}.sav.gz').read_bytes()))
        if case == 'gas24' and len(sys.argv) == 5:
            run(package, output / 'import', (Path(sys.argv[4]).resolve(strict=True), 'import-gas24'))
        if case == 'west24':
            entry = output / 'entry25.sav'
            entry.write_bytes(gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-entry25.sav.gz').read_bytes()))
            floor = run(package, output / 'entry25', (entry, 'entry25'))
            run(package, output / 'entry26', floor)
        if case == 'rest11':
            run(package, output / 'search', (source, 'search11'))
        if case == 'thief6':
            run(package, output / 'warrior', (source, 'warrior6'))
            wand = run(package, output / 'wand', (source, 'wand6'))
            run(package, output / 'detected', wand)
            potion = run(package, output / 'potion', (source, 'potion6'))
            run(package, output / 'levitating', potion)
        saved = run(package, output / 'steps', (source, case))
        road = run(package, output / 'restart', saved)
        if case == 'rest23':
            passage = run(package, output / 'escape', (source, 'east23'))
            landing = run(package, output / 'passage', passage)
            run(package, output / 'landing24', landing)
        if case == 'wander16':
            escaped = run(package, output / "phase", (saved[0], "phase16"))
            run(package, output / "west", (escaped, "west16"))
            landing = run(package, output / 'stairs', (saved[0], 'stairs16'))
            run(package, output / 'landing', landing)
        if case == 'debt22':
            run(package, output / 'drained', road)
            stairs = run(package, output / 'escape', (saved[0], ('escape22', saved[1][1])))
            run(package, output / 'landing', stairs)
        if case == 'glyph20':
            door = run(package, output / 'west', road)
            mana = run(package, output / 'rest', door)
            stairs = run(package, output / 'stairs', mana)
            run(package, output / 'landing', stairs)
            recorded = output / 'air21.sav'
            recorded.write_bytes(gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-air21.sav.gz').read_bytes()))
            escaped = run(package, output / 'escape21', (recorded, 'escape21'))
            run(package, output / 'landing22', escaped)
            rested = run(package, output / 'rest21', (recorded, 'rest21'))
            run(package, output / 'resumed21', rested)
            for encounter in ('air21', 'red21'):
                run(package, output / encounter, (recorded, encounter))
        if case == 'lightning19':
            run(package, output / 'twentieth', road)
        if case == 'cold14':
            run(package, output / 'fifteenth', road)
        if case == 'slow9':
            run(package, output / 'tenth', road)
        if case == 'book6':
            seventh = run(package, output / 'escape', road)
            run(package, output / 'seventh', seventh)
            run(package, output / 'wraith', (road[0], 'wraith6'))
            rat = output / 'rat.sav'
            rat.write_bytes(gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-rat7.sav.gz').read_bytes()))
            run(package, output / 'rat', (rat, 'rat7'))
            south = output / 'south.sav'
            south.write_bytes(gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-rat7-south.sav.gz').read_bytes()))
            run(package, output / 'south', (south, 'rat7-south'))
            eighth = run(package, output / 'stairs8', (south, 'rat-escape'))
            run(package, output / 'eighth', eighth)
        if case == 'goblin5':
            for case in ('glyph5', 'ogre5'):
                run(package, output / case, (saved[0], case))
            run(package, output / 'east', (saved[0], 'east5'))
            run(package, output / 'creeper', (saved[0], 'creeper5'))
            sixth = run(package, output / 'west', (road[0], 'west-stair5'))
            run(package, output / 'sixth', sixth)
            rested = run(package, output / 'road', road)
            run(package, output / 'rested', rested)
            north = run(package, output / 'north', (rested[0], 'road5-north'))
            run(package, output / 'north-restart', north)
        sys.exit(0)
    if sys.argv[3:4] == ['--ring-mace3']:
        source = output / 'landing.sav'
        source.write_bytes(gzip.decompress(Path(__file__).with_name('fixtures').joinpath('ring-mace3.sav.gz').read_bytes()))
        saved = run(package, output / 'pickup', (source, 'ring-mace3'))
        equipped = run(package, output / 'restart', (saved[0], ('equip-mace3', saved[1])))
        run(package, output / 'equipped', equipped)
        sys.exit(0)
    if sys.argv[3:4] == ['--ogre']:
        for spell, cost, damage, ogre in [('Cold Ball', 6, 17, 15), ('Fireball', 7, 19, 11), ('Ball Lightning', 6, 18, 13)]:
            for hp in (10, 36):
                name = spell.lower().replace(' ', '-') + f'-{hp}'
                source = output / (name + '.sav')
                source.write_bytes(gzip.decompress(Path(__file__).with_name('fixtures').joinpath(name + '.sav.gz').read_bytes()))
                saved = run(package, output / name, (source, ('ogre', spell, hp, cost, damage)))
                if hp > damage:
                    run(package, output / (name + '-reload'), saved)
                    native = subprocess.check_output([sys.executable, Path(__file__).with_name('check_episode_two_application_save.py'),
                                                      '--check-ogre-splash', saved[0]])
                    assert json.loads(native) == dict(health=hp-damage, mana=21-cost, ogre=ogre,
                                                      sha256=hashlib.sha256(saved[0].read_bytes()).hexdigest())
                    if spell == 'Cold Ball':
                        pile = run(package, output / 'ogre-pursuit', (saved[0], 'ogre-pursuit'))
                        run(package, output / 'ogre-pile', pile)
                        subprocess.run([sys.executable, Path(__file__).with_name('check_episode_two_application_save.py'),
                                        '--check-ogre-pile', pile[0]], check=True)
                print('PASS Firefox Ogre', name, flush=True)
        sys.exit(0)
    if sys.argv[3:4] in (['--helm-keep'], ['--return-helm'], ['--landing27-to-3'], ['--return3-to-ending'], ['--landing27-to-ending']):
        fixtures = Path(__file__).with_name('fixtures')
        start = {'--helm-keep': 'helm602', '--return-helm': 'helm626', '--landing27-to-3': 'learned27',
                 '--return3-to-ending': 'return603', '--landing27-to-ending': 'learned27'}[sys.argv[3]]
        source = output / f'{start}.sav'
        source.write_bytes(gzip.decompress((fixtures / f'shade-{start}.sav.gz').read_bytes()))
        if start == 'learned27':
            source = landing_to_helm(package, output, source, fixtures)
        if start in ('helm626', 'learned27'):
            source = return_helm(package, output, source, fixtures, current=start == 'learned27')
        if sys.argv[3] not in ('--return-helm', '--landing27-to-3'):
            visit_keep(package, output, source, fixtures, current=start != 'helm602')
        sys.exit(0)
    if sys.argv[3:4] == ['--gold26']:
        source = output / 'gold.sav'
        source.write_bytes(gzip.decompress(Path(__file__).with_name('fixtures').joinpath('gold26.sav.gz').read_bytes()))
        saved = run(package, output / 'get', (source, 'gold26'))
        run(package, output / 'reload', saved)
        native = subprocess.check_output([sys.executable, Path(__file__).with_name('check_episode_two_application_save.py'),
                                          '--check-twenty-six-gold', saved[0]])
        digest = hashlib.sha256(saved[0].read_bytes()).hexdigest()
        assert json.loads(native) == {'nativeGold': 44, 'sha256': digest}
        print('PASS Episode II gold pickup, fresh-process reload and CASTLE2 purse', digest)
        sys.exit(0)
    if sys.argv[3:4] in (['--giant13'], ['--glob13'], ['--dragon13'], ['--pursuit13'], ['--bear13'], ['--trail13'], ['--hill-wait13']):
        source = output / 'landing.sav'
        source.write_bytes(gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-landing13.sav.gz').read_bytes()))
        saved = run(package, output / 'fight', (source, sys.argv[3][2:]))
        if sys.argv[3] in ('--pursuit13', '--trail13', '--hill-wait13'):
            run(package, output / 'restart', saved)
        sys.exit(0)
    if sys.argv[3:4] in (['--north11'], ['--pass11']):
        source = output / 'landing.sav'
        source.write_bytes(gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-landing11.sav.gz').read_bytes()))
        saved = run(package, output / 'north', (source, 'north11'))
        run(package, output / 'restart', saved)
        branch = 'pass11' if sys.argv[3] == '--pass11' else 'wraith11'
        result = run(package, output / branch, (saved[0], branch))
        run(package, output / (branch + '-restart'), result)
        sys.exit(0)
    if sys.argv[3:4] == ['--rune21']:
        source = output / 'landing.sav'
        source.write_bytes(gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-landing21.sav.gz').read_bytes()))
        supplies = run(package, output / 'supplies', (source, 'loot21'))
        charged = run(package, output / 'read', (supplies[0], 'read-rune21'))
        arrival = run(package, output / 'return', charged)
        run(package, output / 'restart', arrival)
        sys.exit(0)
    if sys.argv[3:4] in (['--pass10'], ['--pass12'], ['--pass13'], ['--pass14'], ['--pass15'], ['--pass16'], ['--pass17'], ['--pass18'], ['--pass19'], ['--carryspell19'], ['--evadeblue20'], ['--northspell22'], ['--trapspell23'], ['--trapspell24'], ['--eastspell25'], ['--disarm21'], ['--passspell21'], ['--passspell26'], ['--flight27'], ['--ridge27'], ['--firepath27'], ['--near27'], ['--bolt27'], ['--train27'], ['--westball27'], ['--upward27'], ['--pursuit26'], ['--back25'], ['--wolf25'], ['--earn25'], ['--wight25'], ['--rank425'], ['--ice425'], ['--spectre425'], ['--east425'], ['--giant425'], ['--wraith425'], ['--fire425'], ['--rank525'], ['--shield526'], ['--cross527'], ['--sleep526'], ['--lure527'], ['--gates527'], ['--earth527'], ['--gas527'], ['--green527'], ['--blue527'], ['--rank627'], ['--north627'], ['--escape627'], ['--vampire627'], ['--devil627'], ['--archer627'], ['--east627'], ['--safe627'], ['--fire627'], ['--phase627'], ['--volley627'], ['--pursuit627'], ['--wounded627'], ['--helm627'], ['--helm626'], ['--engage27'], ['--pass20'], ['--bookpath19'], ['--lure20'], ['--cross21'], ['--loot21'], ['--fireball21']):
        route = sys.argv[3][2:]
        source = output / 'landing.sav'
        landing = 'landing' + route[-2:] if route not in ('pass10', 'pass12') else route
        if route in ('carryspell19', 'evadeblue20', 'northspell22', 'trapspell23', 'trapspell24', 'eastspell25', 'disarm21', 'flight27', 'ridge27'):
            landing = 'learned' + route[-2:]
        if route == 'pursuit627':
            landing = 'volley627'
        if route == 'helm626':
            landing = 'helm627'
        if route == 'helm627':
            landing = 'wounded627'
        if route == 'wounded627':
            landing = 'pursuit627'
        if route == 'volley627':
            landing = 'phase627'
        if route == 'phase627':
            landing = 'fire627'
        if route == 'fire627':
            landing = 'safe627'
        if route == 'safe627':
            landing = 'east627'
        if route in ('archer627', 'east627'):
            landing = 'devil627'
        if route == 'devil627':
            landing = 'vampire627'
        if route == 'vampire627':
            landing = 'escape627'
        if route == 'escape627':
            landing = 'north627'
        if route == 'north627':
            landing = 'bolt627'
        if route == 'rank627':
            landing = 'blue527'
        if route == 'blue527':
            landing = 'green527'
        if route == 'green527':
            landing = 'gas527'
        if route == 'gas527':
            landing = 'earth527'
        if route == 'earth527':
            landing = 'gates527'
        if route == 'gates527':
            landing = 'lure527'
        if route == 'lure527':
            landing = 'cross527'
        if route in ('cross527', 'sleep526'):
            landing = 'shield526'
        if route == 'shield526':
            landing = 'rank525'
        if route == 'rank525':
            landing = 'fire425'
        if route == 'fire425':
            landing = 'wraith425'
        if route == 'wraith425':
            landing = 'giant425'
        if route == 'giant425':
            landing = 'east425'
        if route in ('ice425', 'spectre425', 'east425'):
            landing = 'rank425'
        if route == 'rank425':
            landing = 'wight25'
        if route == 'wight25':
            landing = 'earned25'
        if route in ('wolf25', 'earn25'):
            landing = 'back25'
        if route == 'back25':
            landing = 'cloak26'
        if route == 'pursuit26':
            landing = 'upward27'
        if route == 'upward27':
            landing = 'westball27'
        if route == 'westball27':
            landing = 'train27'
        if route == 'engage27':
            landing = 'near27'
        if route == 'near27':
            landing = 'firepath27'
        if route in ('firepath27', 'bolt27', 'train27'):
            landing = 'ridge27'
        if route == 'passspell26':
            landing = 'learned26'
        if route == 'passspell21':
            landing = 'disarmed21'
        source.write_bytes(gzip.decompress(Path(__file__).with_name('fixtures').joinpath(f'shade-{landing}.sav.gz').read_bytes()))
        descended = run(package, output / 'stairs', (source, route))
        followup = run(package, output / 'restart', descended)
        if route in ('escape627', 'vampire627', 'devil627', 'archer627', 'east627', 'safe627', 'fire627', 'phase627', 'volley627', 'pursuit627', 'wounded627', 'helm627', 'helm626'):
            name = 'return626' if route == 'helm626' else route
            fixture = Path(__file__).with_name('fixtures') / f'shade-{name}.sav.gz'
            assert descended[0].read_bytes() == gzip.decompress(fixture.read_bytes())
        if route == 'rank627':
            run(package, output / 'bolt-restart', followup)
        if route == 'bookpath19':
            learned = run(package, output / 'read', (descended[0], 'learn19'))
            run(package, output / 'learned-restart', learned)
            spent = run(package, output / 'cast', (learned[0], 'cast-sleep19'))
            run(package, output / 'cast-restart', spent)
            asleep = run(package, output / 'dragon', (learned[0], 'dragon-sleep19'))
            run(package, output / 'dragon-restart', asleep)
        sys.exit(0)
    if sys.argv[3:4] == ['--bypass9']:
        source = output / 'landing.sav'
        source.write_bytes(gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-armed9.sav.gz').read_bytes()))
        landing = run(package, output / 'bypass', (source, 'bypass9'))
        run(package, output / 'landing-restart', landing)
        # The published game generates Level 10 using live time. Replay the captured browser landing.
        captured = output / 'escape.sav'
        captured.write_bytes(gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-escape10.sav.gz').read_bytes()))
        escaped = run(package, output / 'escape', (captured, 'escape10'))
        run(package, output / 'restart', escaped)
        sys.exit(0)
    if sys.argv[3:4] in (['--armed6'], ['--armed7'], ['--armed8'], ['--armed9'], ['--armed10']):
        route = sys.argv[3][2:]
        source = output / 'landing.sav'
        source.write_bytes(gzip.decompress(Path(__file__).with_name('fixtures').joinpath(f'shade-{route}.sav.gz').read_bytes()))
        descended = run(package, output / 'stairs', (source, route))
        if route == 'armed10':
            run(package, output / 'climb', (source, 'stair10'))
            run(package, output / 'search', (source, 'rest10'))
            pursuit = output / 'pursuit.sav'
            pursuit.write_bytes(gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-pursuit10.sav.gz').read_bytes()))
            run(package, output / 'pursuit', (pursuit, 'pursuit10'))
            sys.exit(0)
        if route == 'armed8':
            slowed = run(package, output / 'gas', (source, 'gas8'))
            run(package, output / 'reload', slowed)
            descended = run(package, output / 'pass', (source, 'pass8'))
        if route == 'armed9':
            run(package, output / 'dust', (source, 'dust9'))
            run(package, output / 'hobgoblin', (source, 'hob9'))
            descended = run(package, output / 'pass', (source, 'pass9'))
        run(package, output / 'restart', descended)
        sys.exit(0)
    if sys.argv[3:4] == ['--blue5']:
        source = output / 'landing.sav'
        source.write_bytes(gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-blue5.sav.gz').read_bytes()))
        run(package, output / 'dragon', (source, 'blue5'))
        equipped = run(package, output / 'helmet', (source, 'helmet5'))
        run(package, output / 'thief', (equipped[0], ('thief5', equipped[1][1])))
        descended = run(package, output / 'reload', equipped)
        run(package, output / 'level6', descended)
        sys.exit(0)
    if sys.argv[3:4] == ['--morning-star4']:
        source = output / 'landing.sav'
        source.write_bytes(gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-star4.sav.gz').read_bytes()))
        armed = run(package, output / 'armed', (source, 'star4'))
        descended = run(package, output / 'restart', armed)
        run(package, output / 'level5', descended)
        sys.exit(0)
    if sys.argv[3:4] == ['--trapdoor4']:
        source = output / 'landing.sav'
        source.write_bytes(gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-trapdoor4.sav.gz').read_bytes()))
        rested = run(package, output / 'south', (source, 'shelter4'))
        escaped = run(package, output / 'restart', rested)
        run(package, output / 'statue', (escaped[0], ('statue4', escaped[1][1])))
        north = run(package, output / 'retreat', escaped)
        run(package, output / 'north', north)
        run(package, output / 'northeast', (source, 'shadow4'))
        sys.exit(0)
    if sys.argv[3:4] == ['--fresh-trap3']:
        source = output / 'fresh3.sav'
        source.write_bytes(gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-fresh-trap3.sav.gz').read_bytes()))
        rat = output / 'rat3.sav'
        rat.write_bytes(gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-rat3.sav.gz').read_bytes()))
        run(package, output / 'rat', (rat, 'rat3'))
        run(package, output / 'east', (source, 'east-bat3'))
        landing = run(package, output / 'fall', (source, 'fresh-fall-west'))
        run(package, output / 'restart', landing)
        sys.exit(0)
    if sys.argv[3:4] == ['--returned-traps']:
        source = output / 'landing.sav'
        source.write_bytes(gzip.decompress(Path(__file__).with_name('fixtures').joinpath('returned-landing3.sav.gz').read_bytes()))
        for case in ('fall-west', 'fall-northwest'):
            saved = run(package, output / case, (source, case))
            run(package, output / (case + '-reload'), saved)
        west = output / 'west.sav'
        west.write_bytes(gzip.decompress(Path(__file__).with_name('fixtures').joinpath('returned-west-4.sav.gz').read_bytes()))
        up = run(package, output / 'west-up', (west, ('west-stair', 9, 'Level 3', 'Column 21, row 17', 'Clock 5676')))
        down = run(package, output / 'west-down', (up[0], ('west-stair', 10, 'Level 4', 'Column 30, row 12', 'Clock 5701')))
        run(package, output / 'west-reload', down)
        sys.exit(0)
    if sys.argv[3:4] == ['--returned-keep']:
        saved = run(package, output / 'keep', returned_keep=True)
        entrance = run(package, output / 'restart', saved, returned_keep=True)
        stair = run(package, output / 'arch', entrance)
        landing = run(package, output / 'stair', stair)
        upstairs = run(package, output / 'landing', landing)
        run(package, output / 'upstairs', upstairs)
        sys.exit(0)
    if sys.argv[3:4] == ['--prepared-cold26']:
        landing = output / 'live26.sav'
        landing.write_bytes(gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-live26.sav.gz').read_bytes()))
        scroll, _ = run(package, output / 'pickup', (landing, 'scroll26'))
        button, _ = run(package, output / 'cancel', (scroll, 'cancel26'))
        escape, _ = run(package, output / 'escape', (scroll, 'escape26'))
        assert button.read_bytes() == escape.read_bytes()
        run(package, output / 'cold', (scroll, 'cold26'))
        aimed = run(package, output / 'keyboard', (scroll, 'keyboard26'))
        assert aimed[1]['health'] == 'Health 3/11' and aimed[1]['position'] == 'Column 4, row 21'
        mouse, _ = run(package, output / 'mouse', (scroll, 'mouse26'))
        assert aimed[0].read_bytes() == mouse.read_bytes()
        run(package, output / 'keyboard-restart', aimed)
        # Diagnostic copy only. Preserve the original Firefox download.
        sample = bytearray(scroll.read_bytes())
        assert sample[148:150] == bytes([11, 0])
        sample[148] = 8
        lethal = output / 'lethal26.sav'
        lethal.write_bytes(sample)
        run(package, output / 'lethal', (lethal, 'lethal26'))
        sample = bytearray(scroll.read_bytes())
        assert sample[338:340] == bytes(2)
        direct = output / 'direct26.sav'
        sample[180:182] = bytes([12, 21])
        direct.write_bytes(sample)
        hit = run(package, output / 'troll', (direct, 'direct26'))
        assert hit[1]['health'] == 'Health 5/11'
        run(package, output / 'troll-restart', hit)
        troll = bytes.fromhex('0214210021002d3200000e000000c6710000020001ff0a15')
        assert sample.count(troll) == 1
        troll_hp = sample.index(troll) + 2
        for case, hp, target_hp in (('kill26', 11, 16), ('indirect26', 3, 8), ('mutual26', 2, 8)):
            sample[148], sample[troll_hp] = hp, target_hp
            kill = output / f'{case}.sav'
            kill.write_bytes(sample)
            result = run(package, output / case, (kill, case))
            if case != 'mutual26':
                assert result[1]['progress'] == 'Character level 2 · 20 XP' and 'Heal Minor Wounds' in result[1]['spells']
                assert result[1]['health'] == ('Health 17/17' if case == 'kill26' else 'Health 1/17')
                run(package, output / f'{case}-restart', result)
        sample = bytearray(scroll.read_bytes())
        sample[338] = 1
        resisted = output / 'resist26.sav'
        resisted.write_bytes(sample)
        saved = run(package, output / 'resisted', (resisted, 'resist26'))
        assert saved[1]['health'] == 'Health 7/11' and saved[0].read_bytes()[338:340] == bytes([1, 0])
        run(package, output / 'restart', saved)
        sys.exit(0)
    prepared_routes = {
        '--prepared-landings': ('render14', 'create15', 'wake17'),
        '--prepared-pursuit24': ('interrupt24', 'dragon24'),
        '--prepared-water27': ('water27',),
        '--bear6': ('bear6',),
        '--pool6': ('pool6',),
    }
    if len(sys.argv) > 3 and sys.argv[3] in prepared_routes:
        routes = prepared_routes[sys.argv[3]]
        for route in routes:
            landing = output / f'{route}.sav'
            fixture = {'create15': 'live15', 'bear6': 'trained6', 'pool6': 'trained6'}.get(route, route)
            landing.write_bytes(gzip.decompress(Path(__file__).with_name('fixtures').joinpath(f'shade-{fixture}.sav.gz').read_bytes()))
            saved = run(package, output / route, (landing, route))
            if route == 'pool6':
                run(package, output / 'restart', saved)
        sys.exit(0)
    if sys.argv[3:4] == ['--prepared-vampire23']:
        landing = output / 'vampire23.sav'
        landing.write_bytes(gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-vampire23.sav.gz').read_bytes()))
        saved = run(package, output / 'vampire23', (landing, 'vampire23'))
        run(package, output / 'restart', (saved, 'vampire23-restart'))
        sys.exit(0)
    if len(sys.argv) > 3 and sys.argv[3] in {f'--prepared-{key}' for key in (*RANK_THREE_DESCENTS, 'bolt9', 'thief9', 'far9')}:
        route = sys.argv[3].removeprefix('--prepared-')
        fixture = {"rank7-return27": "pursuit1362", "rank7-shelter26": "pursuit1362", "rank7-pursuit26": "fiend1362", "rank7-gate26": "vamp1362", "rank7-pair26": "vamp1362", "rank7-spent26": "vamp1362", "rank7-fiend26": "vamp1362", "rank7-vamp26": "glyph1297", "rank7-glyph26": "plate1297", "rank7-plate26": "statue1297", "rank7-bull26": "statue1297", "rank7-lightning26": "statue1297", "rank7-statue26": "marble1245", "rank6-marble26": "wolf1245", "rank6-wolf26": "dark1217", "rank6-dark26": "up1167", "rank6-up26": "hammer1167", "rank6-hammer27": "east1092", "rank6-east27": "gates1092", "rank6-gates27": "ice1092", "rank6-ice27": "corridor1032", "rank6-corridor27": "pile957", "rank6-pile27": "crash957", "rank6-crash27": "sword882", "rank6-sword27": "west882", 'rank6-west27': 'ember822', 'rank6-ember27': 'giant822', 'rank6-giant27': 'eastgate822', 'rank6-eastgate27': 'lure822', 'rank6-lure27': 'identify822', 'rank6-identify27': 'staff822', 'rank6-staff27': 'flask822', 'rank6-flask27': 'shield822', 'rank6-shield27': 'iron822', 'rank6-iron27': 'adult822', 'rank6-adult27': 'armor767', 'rank6-armor27': 'cross767', 'rank6-cross27': 'fiend767', 'rank6-fiend27': 'white767', 'rank6-white27': 'green692', 'rank6-green27': 'pit602', 'rank5-mail27': 'pit602', 'rank5-pit27': 'book542', 'rank5-cast27': 'book542', 'rank5-book27': 'withdraw542', 'rank5-withdraw27': 'chamber542', 'rank5-white27': 'chamber542', 'rank5-search27': 'trained542', 'rank5-blade27': 'trained542', 'rank5-elemental27': 'center482', 'rank5-center27': 'dust482', 'rank5-dust27': 'north442', 'rank5-north27': 'northwest442', 'rank5-northwest27': 'acid442', 'rank5-trap27': 'acid442', 'rank5-acid27': 'fire442', 'rank5-gate27': 'fire442', 'rank5-fire27': 'escape367', 'rank5-glyph27': 'escape367', 'rank5-giant27': 'escape367', 'rank5-escape27': 'phase367', 'rank5-phase27': 'trained367', 'rank5-red27': 'south267', 'rank4-south27': 'return267', 'rank4-return27': 'trained267', 'rank4-wizard27': 'trained222', 'rank4-fire27': 'trained222', 'rank4-dart16': 'rank4-16', 'west10-rank4': 'rank4-10', 'east10-rank4': 'rank4-10', 'bolt9': 'ghost9', 'thief9': 'ghost9', 'far9': 'ghost9', 'recover27': 'blue27', 'acid27': 'giant27', 'passage9': 'wolf9', 'wolf9-win': 'wolf9', 'escape27': 'water27', 'stair27': 'water27', 'northeast27': 'blue27'}.get(route, route)
        landing = output / f'{fixture}.sav'
        landing.write_bytes(gzip.decompress(Path(__file__).with_name('fixtures').joinpath(f'shade-{fixture}.sav.gz').read_bytes()))
        saved = run(package, output / route, (landing, route))
        if route == 'rank7-return27':
            escape = run(package, output / 'escape27', saved, escape27=True)
            rested = run(package, output / 'duel27', escape)
            run(package, output / 'dust27', rested)
            phase = run(package, output / 'phase27', rested, escape27=True)
            strike = run(package, output / 'reload-phase27', phase)
            run(package, output / 'reload-strike27', strike)
        if route in ('rank5-white27', 'rank5-gate27'):
            sys.exit(0)
        run(package, output / 'restart', saved)
        sys.exit(0)
    if sys.argv[3:4] == ["--prepared-statue7"]:
        saved = run(package, output / 'statue7', (Path(sys.argv[4]).resolve(strict=True), 'statue7'))
        run(package, output / 'restart', saved)
        sys.exit(0)
    if sys.argv[3:4] == ["--prepared-snakes4"]:
        prepared = Path(sys.argv[4]).resolve(strict=True)
        for case in ('snake4', 'viper4', 'wolf4'):
            run(package, output / case, (prepared, case))
        for case in ('south4', 'door4'):
            saved = run(package, output / case, (prepared, case))
            run(package, output / (case + '-restart'), saved)
            if case == 'door4':
                cleared = run(package, output / 'goblin4', (saved[0], 'goblin4'))
                run(package, output / 'goblin4-restart', cleared)
                returned = run(package, output / 'return5', (cleared[0], 'return5'))
                run(package, output / 'return5-restart', returned)
                sixth = run(package, output / 'six72', (returned[0], 'six72'))
                run(package, output / 'six72-restart', sixth)
        landing = output / 'terrain30.sav'
        landing.write_bytes(gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-terrain30-6.sav.gz').read_bytes()))
        run(package, output / 'terrain30', (landing, 'terrain30'))
        sys.exit(0)
    if sys.argv[3:4] == ["--prepared-rungnir"]:
        run(package, output / 'speech', (Path(sys.argv[4]).resolve(strict=True), 'rungnir'))
        sys.exit(0)
    if sys.argv[3:4] in (["--prepared-fall17"], ["--prepared-rest20"]):
        prepared = Path(sys.argv[4]).resolve(strict=True)
        case = 'rest20' if sys.argv[3] == '--prepared-rest20' else 'import-fall17'
        saved = run(package, output / case, (prepared, case))
        run(package, output / 'restart', saved)
        sys.exit(0)
    if sys.argv[3:4] == ['--prepared-import26']:
        source = output / 'import26.sav'
        source.write_bytes(gzip.decompress(Path(__file__).with_name('fixtures').joinpath('import26-e8be8eb9.sav.gz').read_bytes()))
        encounter = run(package, output / 'fiend26', (source, 'import-fiend26'))
        run(package, output / 'restart26', encounter)
        sys.exit(0)
    if sys.argv[3:4] in (['--prepared-import24'], ['--prepared-import25']):
        level = int(sys.argv[3][-2:])
        fixture = 'import24-fcbada29.sav.gz' if level == 24 else 'import25-8a5b8d38.sav.gz'
        source = output / f'import{level}.sav'
        source.write_bytes(gzip.decompress(Path(__file__).with_name('fixtures').joinpath(fixture).read_bytes()))
        landing = run(package, output / f'stairs{level}', (source, f'import-stairs{level}'))
        run(package, output / f'restart{level + 1}', landing)
        sys.exit(0)
    if sys.argv[3:4] == ["--prepared-import23"]:
        prepared = Path(sys.argv[4]).resolve(strict=True)
        second = run(package, output / 'second22', (prepared, 'import-second22'))
        landing = run(package, output / 'cross23', second)
        run(package, output / 'restart24', landing)
        ridge = run(package, output / 'ridge22', (prepared, 'import-ridge22'))
        run(package, output / 'horned22', ridge)
        upstairs = run(package, output / 'wait22', (prepared, 'import-wait22'))
        run(package, output / 'wander23', upstairs)
        saved = run(package, output / 'pursuit', (prepared, 'import-pursuit23'))
        run(package, output / 'return', saved)
        sys.exit(0)
    save = run(package, output / 'create')
    run(package, output / 'restart', save)
    check_landing(package, output)
