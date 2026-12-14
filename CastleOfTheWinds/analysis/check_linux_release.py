"""Exercise both episodes from an extracted self-contained Linux x64 release."""
import subprocess
import sys
import tempfile
from pathlib import Path

import check_public_save_restart as api
from check_browser_ending import Firefox, wait_for
from check_episode_two_browser_controls import check as check_episode_two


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
                            original, original_cells = state, cells
                            browser.click('css selector', '#save-game')
                            first = browser.download(set()).rename(folder.parent / 'episode-one.sav')
                        else:
                            assert cells == original_cells
                            for key in ('area', 'x', 'y', 'clock', 'health', 'mana', 'attributes', 'level'):
                                assert state[key] == original[key], key
                        second = check_episode_two(browser, base, second, None, False)
                        print(f'PASS Firefox {browser.version} both episodes, stage {stage + 1}')
                    finally:
                        browser.close()
                finally:
                    server.terminate()


if __name__ == '__main__':
    main(Path(sys.argv[1]).resolve(strict=True))
