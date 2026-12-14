"""Optional real-Firefox prepared ending check; never campaign acceptance.

Requires Firefox and an existing Release build. Saves/profile stay temporary.
Uses the existing composed-save producer and public server lifecycle helpers.
"""
import argparse
import hashlib
import json
import shutil
import socket
import subprocess
import sys
import tempfile
import time
from pathlib import Path


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def wait_for(predicate, description):
    deadline = time.monotonic() + 20
    while time.monotonic() < deadline:
        result = predicate()
        if result:
            return result
        time.sleep(.1)
    raise TimeoutError(description)


class Firefox:
    """Small Marionette client for this check, using Firefox's own WebDriver."""
    def __init__(self, directory):
        self.directory, self.buffer, self.sequence = directory, b'', 0
        self.connection = self.process = None
        profile = directory / 'profile'
        profile.mkdir()
        with socket.socket() as listener:
            listener.bind(('127.0.0.1', 0))
            port = listener.getsockname()[1]
        preferences = {'marionette.port': port, 'browser.download.folderList': 2,
                      'browser.download.dir': str(directory), 'browser.download.useDownloadDir': True,
                      'browser.helperApps.neverAsk.saveToDisk': 'application/octet-stream',
                      'browser.download.always_ask_before_handling_new_types': False}
        (profile / 'user.js').write_text('\n'.join(
            f'user_pref({json.dumps(key)},{json.dumps(value)});' for key, value in preferences.items()))
        self.log = (directory / 'firefox.log').open('w')
        try:
            self.process = subprocess.Popen(['firefox', '--headless', '--no-remote', '--profile',
                                             str(profile), '--marionette'], stdout=self.log, stderr=self.log,
                                            start_new_session=True)
            def connect():
                if self.process.poll() is not None:
                    raise RuntimeError('Firefox exited before connecting')
                try:
                    return socket.create_connection(('127.0.0.1', port), timeout=1)
                except OSError:
                    return None
            self.connection = wait_for(connect, 'Firefox connection')
            self.connection.settimeout(20)
            hello = self.receive()
            if hello.get('marionetteProtocol') != 3:
                raise RuntimeError(f'Unsupported Firefox protocol: {hello}')
            session = self.command('WebDriver:NewSession')
            self.version = session['capabilities']['browserVersion']
        except BaseException:
            self.close()
            raise

    def receive(self):
        while b':' not in self.buffer:
            self.read_more()
        header, rest = self.buffer.split(b':', 1)
        length = int(header)
        self.buffer = rest
        while len(self.buffer) < length:
            self.read_more()
        payload, self.buffer = self.buffer[:length], self.buffer[length:]
        return json.loads(payload)

    def read_more(self):
        chunk = self.connection.recv(65536)
        if not chunk:
            raise EOFError('Firefox connection closed')
        self.buffer += chunk

    def command(self, name, parameters=None):
        self.sequence += 1
        payload = json.dumps([0, self.sequence, name, parameters or {}]).encode()
        self.connection.sendall(str(len(payload)).encode() + b':' + payload)
        while True:
            reply = self.receive()
            if isinstance(reply, list) and reply[:2] == [1, self.sequence]:
                if reply[2]:
                    raise RuntimeError(reply[2])
                return reply[3]

    def script(self, script):
        result = self.command('WebDriver:ExecuteScript', {'script': script, 'args': [],
            'newSandbox': False, 'sandbox': None, 'line': 1, 'filename': 'prepared-ending-check'})
        return result['value'] if isinstance(result, dict) and set(result) == {'value'} else result

    def element(self, using, value):
        matches = self.command('WebDriver:FindElements', {'using': using, 'value': value})
        if len(matches) != 1:
            raise AssertionError(f'Expected one {value}, found {len(matches)}')
        return matches[0]['element-6066-11e4-a52e-4f735466cecf']

    def load(self, base, path):
        self.command('WebDriver:Navigate', {'url': base + '/play.html'})
        wait_for(lambda: self.script('return !document.getElementById("load-save").disabled'), 'Browser load control')
        previous = self.script('return sessionStorage.getItem("castle-opening-session")')
        self.command('WebDriver:ElementSendKeys', {
            'id': self.element('css selector', '#load-save'), 'text': str(path)})
        wait_for(lambda: self.script('return !document.getElementById("game").hidden && '
                                    '!document.getElementById("load-save").disabled && '
                                    'sessionStorage.getItem("castle-opening-session") !== ' + json.dumps(previous)), 'Browser save load')
        return self.script('return sessionStorage.getItem("castle-opening-session")')

    def click(self, using, value):
        if using not in ('css selector', 'xpath'):
            raise ValueError(f'Unsupported selector: {using}')
        selector = json.dumps(value)
        lookup = (f'document.querySelector({selector})' if using == 'css selector' else
                  f'document.evaluate({selector},document,null,XPathResult.FIRST_ORDERED_NODE_TYPE,null).singleNodeValue')
        wait_for(lambda: self.script(f'const e={lookup}; return !!e && !e.disabled && !!e.getClientRects().length'),
                 f'Visible enabled control: {value}')
        self.command('WebDriver:ElementClick', {'id': self.element(using, value)})

    def download(self, previous):
        def finished():
            paths = set(self.directory.glob('*.sav')) - previous
            if len(paths) == 1 and not list(self.directory.glob('*.part')):
                path = paths.pop()
                if path.stat().st_size:
                    return path
        return wait_for(finished, 'Browser save download')

    def close(self):
        if self.connection:
            self.connection.close()
        if self.process:
            self.process.terminate()
            try:
                self.process.wait(timeout=5)
            except subprocess.TimeoutExpired:
                self.process.kill()
                self.process.wait()
        self.log.close()


def check_rest_interrupt(browser, base, prepared, request):
    """Exercise the real browser event handlers with a prepared timed selector."""
    game = browser.load(base, prepared)
    browser.command('WebDriver:ElementSendKeys', {'id':browser.element('css selector', '#scene'), 'text':'r'})
    wait_for(lambda: browser.script('return !![...document.querySelectorAll("button")].find('
             'b=>b.textContent==="Cancel Identify"&&!b.disabled)'), 'Rest selector UI')
    # Delay only the selector HTTP request so WebDriver can deliver a real key while it is in flight.
    browser.script('window.originalRestFetch=window.fetch;window.fetch=(url,opts)=>'
                   'String(url).includes("/spells/identify")?new Promise(resolve=>setTimeout(resolve,300))'
                   '.then(()=>window.originalRestFetch(url,opts)):window.originalRestFetch(url,opts);')
    browser.click('xpath', '//button[normalize-space()="Cancel Identify"]')
    browser.command('WebDriver:PerformActions', {'actions':[{'type':'key', 'id':'keyboard', 'actions':[
        {'type':'keyDown', 'value':'\ue00c'}, {'type':'keyUp', 'value':'\ue00c'}]}]})
    wait_for(lambda: browser.script('return document.getElementById("message").textContent.includes('
             '"You are interrupted!")'), 'Interrupted rest UI')
    state = request(base, '/api/games/' + game)['state']
    assert state['health'] < state['maximumHealth'] and 'You are interrupted!' in state['message']
    return dict(preparedState=True, webdriverKeyboard=True, selectorRequestDelayMs=300, selector='Identify',
                health=state['health'], maximumHealth=state['maximumHealth'])


def check_fatal_merchant_equipment(browser, base, directory, request):
    from check_public_chapters import prepare_fatal_merchant_equipment
    save=prepare_fatal_merchant_equipment(base,(directory / 'junk-store.sav').read_bytes())
    path=directory / 'fatal-merchant-equipment.sav';path.write_bytes(save)
    game=browser.load(base,path);prefix='/api/games/'+game
    state=request(base,prefix)['state'];scene=request(base,prefix+'/scene')['scene']
    shop=next(obj['position'] for obj in scene['objects'] if obj['state'][5]>>2==6)
    directions=((0,-1),(1,-1),(1,0),(1,1),(0,1),(-1,1),(-1,0),(-1,-1))
    action=directions.index((shop['x']-state['x'],shop['y']-state['y']))+1
    browser.click('css selector',f'#movement-controls button[data-action="{action}"]')
    wait_for(lambda:request(base,prefix)['state']['merchant'] is not None,'Fatal-equipment merchant entry')
    item=next(item for item in request(base,prefix)['state']['equipment'] if item['slot']==6)
    browser.click('xpath',f'//ul[@id="equipment-list"]//button[@aria-label="Hold {item["name"]} in your free hand"]')
    wait_for(lambda:request(base,prefix)['state']['deathReason'],'Fatal-equipment death')
    reason='Killed by a fatally low Strength'
    wait_for(lambda:browser.script('return document.getElementById("message").innerText')==reason,'Fatal-equipment death text')
    state=request(base,prefix)['state']
    assert state['deathReason']==reason and state['merchant'] is None
    return dict(preparedPlayerAttributes=True,originalFactoryItem=True,visibleDeathReason=reason,
                publicBrowserActions=True,fullCampaign=False)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--project', type=Path, default=Path(__file__).resolve().parents[1])
    parser.add_argument('--report', type=Path, required=True)
    args = parser.parse_args()
    project = args.project.resolve()
    sys.path.insert(0, str(project / 'analysis'))
    from check_public_save_restart import (start_server, stop_server, request, effect, story_flags,
                                           require_inactive_caches_preserved)
    if not shutil.which('firefox'):
        raise RuntimeError('Firefox is required; this check must not silently skip')
    source = subprocess.check_output(['git', 'rev-parse', 'HEAD'], cwd=project, text=True).strip()
    if subprocess.check_output(['git', 'status', '--porcelain', '--untracked-files=no'], cwd=project):
        raise RuntimeError('Browser validation requires a clean tracked source tree')
    assembly = project / 'bin/Release/net10.0/CastleOfTheWinds.dll'
    assembly_hash = digest(assembly)
    start = time.monotonic()
    with tempfile.TemporaryDirectory(prefix='cotw-browser-ending-') as temporary:
        directory = Path(temporary)
        groups, prepared = directory / 'groups.json', directory / 'pre-ending.sav'
        groups.write_text(json.dumps(['BurnedTownEntryStorySelfTest', 'WorldEffectContinuationSelfTest', 'ContainerInventorySelfTest']))
        import os
        with (directory / 'prepare.log').open('w') as output:
            subprocess.run(['dotnet', str(assembly), '--self-test', '--suite', 'all',
                            '--groups-file', str(groups)], cwd=project, check=True, stdout=output,
                           stderr=subprocess.STDOUT, env=os.environ | {
                               'COTW_PREPARED_ENDING_SAVE_PATH': str(prepared),
                               'COTW_TEST_SCORE_DIRECTORY': str(directory / 'scores')})
        process, base = start_server()
        browser = None
        try:
            browser = Firefox(directory)
            browser.load(base, directory / 'container-windows.sav')
            assert browser.script('return document.querySelectorAll(".other-container").length') == 2
            browser.click('xpath', "(//section[@class='other-container']/button)[1]")
            wait_for(lambda: browser.script('return !!document.querySelector("#container-items button")'),
                     'Select parent pane containing the nested bag')
            browser.click('css selector', '#container-close')
            wait_for(lambda: browser.script('return document.querySelector("#container-inventory").hidden'),
                     'Close selected pane')
            assert browser.script('return document.querySelectorAll(".other-container").length') == 2
            browser.click('xpath', "(//section[@class='other-container']/button)[1]")
            wait_for(lambda: browser.script('return !document.querySelector("#container-inventory").hidden'),
                     'Select nested bag after closing its parent')
            assert browser.script('return document.querySelectorAll(".other-container").length') == 1
            game = browser.load(base, prepared)
            prefix = '/api/games/' + game
            assert request(base, prefix)['state']['area'] == 20
            browser.click('xpath', '//button[normalize-space()="Use"]')
            wait_for(lambda: browser.script('return !document.getElementById("story-windows").hidden && '
                '[...document.querySelectorAll("#story-windows button")].some(x=>!x.disabled)'), 'Page15 UI')
            page = request(base, prefix)['state']['story']
            assert page['id'] == 15
            assert page['text'].strip() in browser.script('return document.getElementById("story-windows").innerText')
            # Observe real UI requests; do not issue gameplay commands from this script.
            browser.script('window.endingResponses=[];window.endingSaveState=null;const originalFetch=window.fetch;'
                'window.fetch=(...args)=>originalFetch(...args).then(response=>{'
                'if(String(args[0]).includes("/story/"))response.clone().json().then(body=>{'
                'window.endingResponses.push({path:String(args[0]).split("/").slice(-2).join("/"),'
                'status:response.status,phase:body.ending?.phase??null,winner:body.deathReason});'
                'if(body.ending?.phase==="save")window.endingSaveState=body;});return response;});')
            previous = set(directory.glob('*.sav'))
            browser.click('css selector', '#story-windows button')
            wait_for(lambda: browser.script('return document.getElementById("message").innerText==="A Total Winner"'), 'Winner UI')
            stream = browser.download(previous).read_bytes()
            saved = browser.script('return window.endingSaveState')
            responses = browser.script('return window.endingResponses')
            assert saved and saved['ending']['phase'] == 'save', responses
            stop_server(process)
            process, base = start_server()  # Fresh application process; load the browser's actual download.
            downloaded = directory / 'ending-download.sav'
            downloaded.write_bytes(stream)
            prefix = '/api/games/' + browser.load(base, downloaded)
            restored = request(base, prefix)['state']
            for key in ('area', 'x', 'y', 'clock', 'health', 'maximumHealth', 'mana', 'maximumMana',
                        'level', 'wallet', 'bank', 'attributes', 'female'):
                assert restored[key] == saved[key], key
            assert [(item['name'], item['price']) for item in restored['bag']] == [
                (item['name'], item['price']) for item in saved['bag']], 'bag'
            assert [(item['slot'], item['name']) for item in restored['equipment']] == [
                (item['slot'], item['name']) for item in saved['equipment']], 'equipment'
            previous = set(directory.glob('*.sav'))
            browser.click('css selector', '#save-game')
            roundtrip = browser.download(previous).read_bytes()
            assert effect(roundtrip) == effect(stream)
            assert story_flags(roundtrip) == story_flags(stream)
            floors = require_inactive_caches_preserved(stream, roundtrip, 20)
            rest = check_rest_interrupt(browser, base, directory / 'timed-rest-player-10.sav', request)
            fatal_equipment = check_fatal_merchant_equipment(browser, base, directory, request)
            assert digest(assembly) == assembly_hash
            assert subprocess.check_output(['git', 'rev-parse', 'HEAD'], cwd=project, text=True).strip() == source
            assert not subprocess.check_output(['git', 'status', '--porcelain', '--untracked-files=no'], cwd=project)
            report = dict(result='PASS prepared real-browser ending', sourceCommit=source,
                assemblySha256=assembly_hash, browser='Firefox ' + browser.version,
                helperSha256=digest(Path(__file__)), elapsedSeconds=round(time.monotonic() - start, 3),
                preparedState=True, fullNewCharacterCampaign=False, page=15, endingPhase='save',
                winnerText='A Total Winner', saveStreamBytes=len(stream),
                saveStreamSha256=hashlib.sha256(stream).hexdigest(), freshProcessBrowserLoad=True,
                inactiveFloorPayloadsMatched=floors, endingResponses=responses, restInterrupt=rest,
                fatalMerchantEquipment=fatal_equipment)
            args.report.parent.mkdir(parents=True, exist_ok=True)
            args.report.write_text(json.dumps(report, indent=2) + '\n')
            print(json.dumps(report))
        finally:
            if browser:
                browser.close()
            stop_server(process)


if __name__ == '__main__':
    main()
