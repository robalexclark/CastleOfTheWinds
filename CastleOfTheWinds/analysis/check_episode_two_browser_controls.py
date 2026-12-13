"""Check Episode II dungeon controls through Firefox with original saves and a fresh server."""
import tempfile
from pathlib import Path

from check_browser_ending import Firefox, wait_for
import check_public_save_restart as api


def check(browser, base, path):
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
        click('[data-action="42"]')
        wait_for(lambda: ready() and read('#message') == 'You find a trap!', 'Discover trap')
        clock = read('#clock')
        key('s')
        wait_for(lambda: ready() and read('#clock') != clock, 'Repeat Search')
        assert 'find a trap' not in read('#message')
        click('#save-character')
        return browser.download(set())
    for action, level in [(9, 17), (10, 18), ('<', 17), ('>', 18)]:
        if isinstance(action, int):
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


    for hp in (45, 23, 6, -17):
        key("s")
        wait_for(lambda: read("#health").startswith(f"Health {hp}/") and (ready() if hp > 0 else
                 browser.script("return document.activeElement.id === 'new-character'")),
                 f"Ice Devil attack to {hp} HP")
        message = read("#message")
        assert ("freezes you!" if hp == 6 else "bites you!") in message, message
        assert "You are interrupted!" in message, message
    assert not ready()


def main():
    path = api.ROOT / 'evidence/ghidra/episode-2-application-save-active-level-18.bin'
    with tempfile.TemporaryDirectory() as directory:
        for stage in range(2):
            folder = Path(directory) / str(stage)
            folder.mkdir()
            process, base = api.start_server()
            try:
                browser = Firefox(folder)
                try:
                    path = check(browser, base, path)
                finally:
                    browser.close()
            finally:
                api.stop_server(process)
    print('PASS Episode II Firefox Search, save, fresh-process reload, stairs and Ice Devil attacks')


if __name__ == '__main__':
    main()
