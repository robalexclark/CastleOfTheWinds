"""Check Episode II dungeon controls through Firefox with original saves and a fresh server."""
import hashlib
import json
import subprocess
import sys
import tempfile
from pathlib import Path

from check_browser_ending import Firefox, wait_for
import check_public_save_restart as api


def check_target_routes(browser):
    # Isolate browser dispatch from combat using the loaded map and synthetic pending targets.
    for target in ('haste-monster', 'teleport-away', 'clone-monster', 'transmogrify-monster',
                   'cold-ball', 'light', 'clairvoyance-spell', 'clairvoyance'):
        group = 'items' if target == 'clairvoyance' else 'spells'
        for action in ('target', 'cancel'):
            path = browser.script(f"""
                const script = document.createElement("script");
                script.textContent = `(() => {{
                const original = request;
                let path;
                try {{
                    state.targeting = '{target}';
                    showState(); setBusy(false);
                    request = url => {{ path = url.split('/').slice(-2).join('/'); throw Error('dispatch check'); }};
                    document.querySelector('{"#scene" if action == "target" else "#cancel-target"}').click();
                    document.body.dataset.route = path;
                }} finally {{
                    request = original;
                    state.targeting = null;
                    showState(); setBusy(false);
                }}
                }})();`;
                document.body.append(script); script.remove();
                return document.body.dataset.route;
            """)
            assert path == f'{group}/{action}', (target, path)


def map_pointer(browser, dx=0, dy=0, *, drag=False, double=False):
    x,y = browser.script(r"""
        const c=document.querySelector('#scene'), [x,y]=document.querySelector('#position').textContent.match(/\d+/g).map(Number);
        document.querySelector('#viewport').scrollIntoView({block:'center'});
        const b=c.getBoundingClientRect();
        return [Math.round(b.left+(x+.5)*32),Math.round(b.top+(y+.5)*32)];
    """)
    def point(dx, dy):
        return {'type':'pointerMove', 'x':x+dx*32, 'y':y+dy*32, 'duration':0}
    down, up = ({'type':k, 'button':0} for k in ('pointerDown','pointerUp'))
    actions = [point(0,0), down, point(dx,dy), up] if drag else [point(dx,dy)] + [down,up]*(2 if double else 1)
    browser.command('WebDriver:PerformActions', {'actions':[{'type':'pointer','id':'mouse',
        'parameters':{'pointerType':'mouse'},'actions':actions}]})


def check(browser, base, path, north_after, attack):
    def read(selector):
        return browser.script(f'return document.querySelector("{selector}").textContent')

    def click(selector):
        browser.click('css selector', selector)

    def key(text):
        browser.command('WebDriver:ElementSendKeys', {
            'id': browser.element('css selector', '#scene'), 'text': text})

    def ready():
        return browser.script('return !document.querySelector("#save-character").disabled')

    browser.command('WebDriver:Navigate', {'url': base + '/episode-two.html'})
    browser.command('WebDriver:ElementSendKeys', {
        'id': browser.element('css selector', '#load-save'), 'text': str(path)})
    click('#load-character')
    wait_for(ready, 'Load Episode II save')
    for action in (9, 10, 42):
        browser.element('css selector', f'[data-action="{action}"]')
    if path.suffix == '.bin':
        assert read('#level') == 'Level 18'
        check_target_routes(browser)
        click('[data-action="42"]')
        wait_for(lambda: ready() and read('#message') == 'You find a trap!', 'Discover trap')
        clock = read('#clock')
        key('s')
        wait_for(lambda: ready() and read('#clock') != clock, 'Repeat Search')
        assert 'find a trap' not in read('#message')
        click('#save-character')
        return browser.download(set())
    for action, level in [(9, 17), (10, 18), ('<', 17), ('>', 18)]:
        if isinstance(action, int) and attack:
            map_pointer(browser, double=True)
        elif isinstance(action, int):
            click(f'[data-action="{action}"]')
        else:
            key(action)
        wait_for(ready, f'Stair action {action}')
        assert read('#level') == f'Level {level}', read('#message')
        if action == '<':
            assert 'The Very Old Green Dragon lashes you!' in read('#message')
            assert read('#health').startswith('Health 80/')
        else:
            assert not read('#message').strip(), read('#message')


    # Each branch starts from the same download in a new process.
    health = {
        None: (45, 23, 6, -17),
        0: (80, 50, 39, 9, -8),
        2: (45, 23, 13, 14),
    }
    for turn, hp in enumerate((80, 56, 24, 12) if attack else health[north_after]):
        if turn == north_after:
            click('[data-action="1"]')
            wait_for(lambda: ready() and read('#position') == 'Column 8, row 39', 'Leave stair')
        elif attack:
            if turn == 1:
                map_pointer(browser, 0, 3, drag=True)
            else:
                map_pointer(browser, 0, 1)
        else:
            key('s')
        wait_for(lambda: read("#health").startswith(f"Health {hp}/") and (ready() if hp > 0 else
                 browser.script("return document.activeElement.id === 'new-character'")),
                 f"Ice Devil turn to {hp} HP")
        message = read("#message").strip()
        if attack and turn:
            assert read('#position') == 'Column 8, row 39'
            expected = "The Ice Devil blocks your swing!" if turn == 2 else "You missed the Ice Devil!"
            assert message.startswith(expected), message
            assert ("freezes you!" if turn == 3 else "bites you!") in message, message
        elif turn == 2:
            assert "The Ice Devil freezes you!" in message, message
        elif hp == 80:
            assert not message, message
        elif hp == 14:
            assert message == "You are interrupted!", message
        else:
            assert "The Ice Devil bites you!" in message, message
        assert ("You are interrupted!" in message) == (not attack and turn != north_after), message
    assert ready() == (hp > 0)
    if attack:
        click('#save-character')
        return browser.download(set())


def main():
    path = api.ROOT / 'evidence/ghidra/episode-2-application-save-active-level-18.bin'
    with tempfile.TemporaryDirectory() as directory:
        for stage, (north_after, attack) in enumerate(((None, False), (None, False), (0, False), (2, False), (0, True))):
            folder = Path(directory) / str(stage)
            folder.mkdir()
            process, base = api.start_server()
            try:
                browser = Firefox(folder)
                try:
                    download = check(browser, base, path, north_after, attack)
                    if stage == 0:
                        path = download
                    if attack:
                        result = subprocess.run(
                            [sys.executable, str(api.ROOT / "analysis/check_episode_two_application_save.py"),
                             "--check-ice-devil", str(download)], check=True, stdout=subprocess.PIPE, text=True)
                        data = download.read_bytes()
                        assert json.loads(result.stdout) == {
                            "nativeIceDevil": True, "bytes": len(data), "sha256": hashlib.sha256(data).hexdigest()}
                        print(result.stdout.strip(), file=sys.stderr)
                finally:
                    browser.close()
            finally:
                api.stop_server(process)
    print('PASS Episode II Firefox Search, save, fresh-process reload, stairs and Ice Devil attacks')


if __name__ == '__main__':
    main()
