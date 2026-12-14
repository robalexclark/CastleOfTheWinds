"""Exercise both episodes from an extracted self-contained Linux x64 release."""
import subprocess
import sys
import tempfile
from pathlib import Path

import check_public_save_restart as api
from check_browser_ending import Firefox, wait_for
from check_episode_two_browser_controls import check as check_episode_two


def check_windows(browser, episode):
    def click(selector):
        browser.click('css selector', selector)

    def layout():
        return browser.script("""
            const map = document.querySelector('#viewport');
            const status = document.querySelector('#readouts .statusbar');
            return [getComputedStyle(map).maxHeight, status.clientWidth,
                document.querySelector('#clock, #time').textContent];
        """)

    click('#window-menu summary')
    original = layout()
    for selector in ('#map-height', '#status-width'):
        browser.command('WebDriver:ElementSendKeys', {
            'id': browser.element('css selector', selector), 'text': '\ue011'})
    resized = layout()
    assert resized[0] != original[0] and resized[1] < original[1] and resized[2] == original[2]
    click('#arrange-all')
    assert layout() == original
    click('#tile-items')
    assert browser.script('return getComputedStyle(document.querySelector(".items")).display') == 'grid'
    click('#auto-arrange')
    if episode == 1:
        click('#bag summary')
        assert browser.script('return document.querySelector(".items").classList.contains("tiled")')
        click('#bag summary')
    click('#auto-arrange')
    assert not browser.script('return document.querySelector(".items").classList.contains("tiled")')
    click('#window-menu summary')
    assert layout() == original


def check_help(browser, episode):
    if episode == 1:
        browser.command('WebDriver:ElementSendKeys', {
            'id': browser.element('css selector', '#scene'), 'text': '\ue031'})
    else:
        browser.click('css selector', '#open-help')
    count = 109 if episode == 1 else 128
    wait_for(lambda: browser.script('return document.querySelector("#game-help[open] select")?.length') == count,
             'Local help topics')

    def search(term):
        field = browser.element('css selector', '#game-help input')
        browser.command('WebDriver:ElementClear', {'id': field})
        browser.command('WebDriver:ElementSendKeys', {'id': field, 'text': term})

    search('extra-dimensional portal')
    assert browser.script('return document.querySelector("#game-help select").selectedOptions[0].text') == 'Phase Door'
    search('Giant Ant' if episode == 1 else 'Ice Devil')
    wait_for(lambda: browser.script('return document.querySelector("#game-help article img")?.naturalWidth'),
             'Bestiary illustration')
    search('Order Information')
    assert browser.script('return document.querySelector("#game-help article strong").textContent').startswith('Historical')
    assert not browser.script('return !!document.querySelector("#game-help article :is(a,button,input,form)")')
    search('no-such-topic')
    assert browser.script('return document.querySelector("#game-help select").length') == 0
    browser.click('css selector', '#game-help button')
    assert not browser.script('return document.querySelector("#game-help").open')


def main(package):
    for name in ('castle1/CASTLE1.EXE', 'castle2/CASTLE2.EXE'):
        assert (package / 'castwind' / name).read_bytes() == (api.SOURCE / name).read_bytes()
    first = api.NATIVE_PAGE15_SAVE
    second = api.ROOT / 'evidence/ghidra/episode-2-application-save-active-level-18.bin'
    with tempfile.TemporaryDirectory(prefix='cotw-linux-') as temporary:
        for stage in range(2):
            folder = Path(temporary) / str(stage)
            folder.mkdir()
            base = f'http://127.0.0.1:{api.port()}'
            env = {'CASTLE_HTTP_URL': base, 'HOME': str(folder), 'PATH': '', 'DOTNET_ROOT': str(folder),
                   'Logging__LogLevel__Default': 'Warning'}
            with subprocess.Popen([package / 'CastleOfTheWinds'], cwd=folder, env=env) as server:
                try:
                    def ready():
                        if server.poll() is not None:
                            raise RuntimeError(f'Game exited with status {server.returncode}')
                        try:
                            return api.request(base, '/api/episodes')
                        except OSError:
                            return False
                    wait_for(ready, 'Packaged game startup')
                    mappings = Path(f'/proc/{server.pid}/maps').read_text()
                    assert str(package / 'libcoreclr.so') in mappings
                    browser = Firefox(folder)
                    try:
                        game = browser.load(base, first)
                        prefix = '/api/games/' + game
                        state = api.request(base, prefix)['state']
                        cells = api.request(base, prefix + '/scene')['scene']['cells']
                        if not stage:
                            check_windows(browser, 1)
                            check_help(browser, 1)
                            original, original_cells = state, cells
                            browser.click('css selector', '#save-game')
                            first = browser.download(set()).rename(folder.parent / 'episode-one.sav')
                        else:
                            assert cells == original_cells
                            for key in ('area', 'x', 'y', 'clock', 'health', 'mana', 'attributes', 'level'):
                                assert state[key] == original[key], key
                        second = check_episode_two(browser, base, second, None, False)
                        if not stage:
                            check_windows(browser, 2)
                            check_help(browser, 2)
                        print(f'PASS Firefox {browser.version} both episodes, stage {stage + 1}')
                    finally:
                        browser.close()
                finally:
                    server.terminate()


if __name__ == '__main__':
    main(Path(sys.argv[1]).resolve(strict=True))
