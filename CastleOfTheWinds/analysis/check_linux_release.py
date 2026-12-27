"""Exercise both episodes from an extracted self-contained Linux x64 release."""
import base64
import gzip
import hashlib
import json
import subprocess
import sys
import tempfile
from pathlib import Path

import check_public_save_restart as api
from check_browser_ending import Firefox, wait_for
from check_episode_two_browser_controls import check as check_episode_two, map_pointer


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


def check_market(browser, save, imported=False):
    def click(selector):
        browser.click('css selector', selector)

    def ready():
        return browser.script("return !document.querySelector('#save-character').disabled")

    def check_character_details():
        click('#character-stats summary')
        if not save.exists():
            click('#rename')
            browser.command('WebDriver:ElementSendKeys', {
                'id': browser.element('css selector', '#name-input'), 'text': 'Éira'})
            click('#name-dialog [value=apply]')
            wait_for(ready, 'Apply character name')
        else:
            assert save.read_bytes()[256:261] == b'\xc9ira\0'
        assert browser.script("return document.querySelector('#character-name').textContent") == 'Éira'
        assert browser.script("""return Array.from(document.querySelectorAll('#attribute-values tr'),
            row=>[row.cells[0].textContent,...Array.from(row.querySelectorAll('meter'),m=>m.value)])""") == [
            ['Strength', 60, 60], ['Intelligence', 60, 60], ['Constitution', 60, 60], ['Dexterity', 50, 50]]
        assert browser.script("""return Array.from(document.querySelectorAll('#character-stats table:last-child td'),
            cell=>cell.textContent.replace(/[^0-9()%a-z³]/gi,''))""") == [
            'Easy', '10XP', '0', '1500(37000)g', '1650(1000000)cm³', '100%', '200%']
        click('#character-stats summary')

    def stock():
        return browser.script("""return [document.querySelector('#market-title').textContent,
            Array.from(document.querySelectorAll('#market-stock li'), e=>e.firstChild.textContent+e.querySelector('strong').textContent),
            document.querySelector('#market').hidden,document.querySelector('#position').textContent,
            document.querySelector('#market-funds').textContent]""")

    wait_for(lambda: browser.script("return !document.querySelector('#new-character').disabled"), 'New character ready')
    click('#new-character')
    held = save.with_name('held.sav')

    def clock_tick():
        return int(browser.script("return document.querySelector('#clock').textContent.split(' ')[1]"))

    if imported:
        loading = save.exists()
        browser.command('WebDriver:ElementSendKeys', {
            'id': browser.element('css selector', '#load-save' if loading else '#import-save'),
            'text': str(save if loading else api.NATIVE_PAGE15_SAVE)})
        click('#load-character' if loading else '#import-character')
        if not loading:
            wait_for(lambda: browser.script("return !document.querySelector('#story').hidden"), 'Prepared import story')
            click('#continue-story')
        wait_for(ready, 'Imported merchant session')
        if not loading:
            for action in '3333311':
                click(f'[data-action="{action}"]')
                wait_for(ready, 'Walk imported character to market')
            previous = set(browser.directory.glob('*.sav'))
            click('#save-character')
            browser.download(previous).rename(save)
        title, names, hidden, position, funds = stock()
        assert not hidden and position == 'Column 33, row 21' and len(names) == 15
        return stock()
    if not save.exists():
        for i, value in enumerate((60, 60, 60, 50), 1):
            field = browser.element('css selector', f'.attributes label:nth-child({i}) input')
            browser.command('WebDriver:ElementClear', {'id': field})
            browser.command('WebDriver:ElementSendKeys', {'id': field, 'text': str(value)})
        click('#begin')
        wait_for(ready, 'Market character creation')
        check_character_details()
        scene = browser.element('css selector', '#scene')
        # Check all directions and pickup dispatch without moving the market route.
        assert browser.script("""
            const script=document.createElement('script');
            script.textContent=`(() => {
                const original=move, calls=[];
                const capture=e=>{calls.push(e.currentTarget.id);e.stopImmediatePropagation();};
                const pickups=[getItemsButton,takeFreeHandButton];
                try {
                    move=action=>calls.push(action);
                    pickups.forEach(b=>b.addEventListener('click',capture,true));
                    for(const key of '89632147gf'){
                        canvas.dispatchEvent(new KeyboardEvent('keydown',{key}));
                        canvas.dispatchEvent(new KeyboardEvent('keydown',{key,ctrlKey:true}));
                        if(key==='g'||key==='f')canvas.dispatchEvent(new KeyboardEvent('keydown',{key,repeat:true}));
                    }
                    canvas.dataset.calls=JSON.stringify(calls);
                } finally {
                    move=original;
                    pickups.forEach(b=>b.removeEventListener('click',capture,true));
                }
            })();`;
            document.body.append(script);script.remove();
            return JSON.parse(document.querySelector('#scene').dataset.calls);
        """) == [1,2,3,4,5,6,7,8,'get-items','take-free-hand']
        clock = browser.script("return document.querySelector('#clock').textContent")
        browser.command('WebDriver:ElementSendKeys', {'id': scene, 'text': 'm'})
        assert browser.script("""
            const v=document.querySelector('#viewport'), c=document.querySelector('#scene');
            return document.querySelector('#map-mode').getAttribute('aria-pressed')==='true' &&
                v.scrollWidth===v.clientWidth && v.scrollHeight===v.clientHeight &&
                c.clientHeight<c.height && Math.abs(c.clientWidth*c.height/c.width-c.clientHeight)<2;
        """)
        def player_pixel():
            return browser.script(r"""
                const [x,y]=document.querySelector('#position').textContent.match(/\d+/g).map(Number);
                return Array.from(document.querySelector('#scene').getContext('2d').getImageData(x*32,y*32,1,1).data);
            """)
        original_pixel = player_pixel()
        click('#fast-map')
        assert player_pixel() == [255, 223, 85, 255] and player_pixel() != original_pixel
        browser.script(r"""
            const c=document.querySelector('#scene'), b=c.getBoundingClientRect();
            const [x,y]=document.querySelector('#position').textContent.match(/\d+/g).map(Number);
            c.dispatchEvent(new MouseEvent('contextmenu',{clientX:b.left+(32*x+16)*b.width/c.width,
                clientY:b.top+(32*y+16)*b.height/c.height,button:2}));
        """)
        wait_for(lambda: browser.script("return document.querySelector('#site[open] p')?.textContent.includes('You are here.')"), 'Fast map site popup')
        click('#site button')
        click('#map-mode')
        assert player_pixel() == original_pixel
        click('#fast-map')
        assert browser.script("return document.querySelector('#scene').clientWidth===document.querySelector('#scene').width")
        assert browser.script("return document.querySelector('#clock').textContent") == clock
        browser.script("document.querySelector('#scene').focus()")
        for key, selector in [('i', '#free-hand li'), ('\ue004', '#bag li'),
                              ('\ue004', '#equipment li:first-child'), ('j', '#equipment li:nth-child(2)'),
                              ('k', '#equipment li:first-child'), ('\ue00c', '#scene')]:
            browser.command('WebDriver:ElementSendKeys', {
                'id': browser.element('css selector', ':focus'), 'text': key})
            assert browser.script(f"return document.activeElement.matches('{selector}')"), selector
        assert browser.script("return document.querySelector('#clock').textContent") == clock
        def view_position():
            return browser.script("return [document.querySelector('#viewport').scrollTop, document.querySelector('#position').textContent, document.querySelector('#clock').textContent]")
        top, position, tick = view_position()
        for key in ('v', 'k'):
            browser.command('WebDriver:ElementSendKeys', {'id': scene, 'text': key})
        assert view_position() == [top - 32, position, tick]
        browser.command('WebDriver:ElementSendKeys', {'id': scene, 'text': '\ue00c'})
        assert view_position() == [top, position, tick]
        for key in ('v', 'j', '\ue007'):
            browser.command('WebDriver:ElementSendKeys', {'id': scene, 'text': key})
        assert view_position() == [top, position, tick]
        assert not browser.script("return document.querySelector('#message').textContent.trim()")
        for key in ('x', '6', '\ue00c'):
            browser.command('WebDriver:ElementSendKeys', {'id': scene, 'text': key})
        assert browser.script("return document.querySelector('#target-cursor').hidden")
        for key in ('x', '\ue007'):
            browser.command('WebDriver:ElementSendKeys', {'id': scene, 'text': key})
        wait_for(lambda: ready() and browser.script("return document.querySelector('#message').textContent.includes('You are here.')"), 'Inspect player')
        assert browser.script("return document.querySelector('#clock').textContent") == clock
        for key, expected in [('o', 'Nothing there to open'), ('c', "You're in the way!")]:
            for stroke in (key, '\ue007'):
                browser.command('WebDriver:ElementSendKeys', {'id': scene, 'text': stroke})
            wait_for(lambda: ready() and browser.script("return document.querySelector('#message').textContent") == expected, 'Door refusal')
            assert browser.script("return document.querySelector('#clock').textContent") == clock
        for key in 'gf':
            browser.command('WebDriver:ElementSendKeys', {'id': scene, 'text': key})
            wait_for(ready, 'Check empty floor')
            assert browser.script("return document.querySelector('#message').textContent") == 'Floor is Empty!'
        map_pointer(browser, 2, 0, drag=True)
        wait_for(lambda: ready() and stock()[3] == 'Column 30, row 23', 'Drag player two squares east')
        for key in '66688':
            browser.command('WebDriver:ElementSendKeys', {'id': scene, 'text': key})
            wait_for(ready, 'Walk to market with numeric keys')
        title, names, hidden, position, funds = stock()
        assert funds == 'Carrying 0 with 0 in the bank.'
        assert title == "Steinthor Thorlaksson's House of Magic" and not hidden
        assert position == 'Column 33, row 21' and len(names) == 15 and names[0] == 'Potion of Levitation 440'
        original = stock()
        browser.script("document.querySelector('#market-stock li').dispatchEvent(new MouseEvent('contextmenu'))")
        assert browser.script("return document.querySelector('#site[open] p').textContent") == 'Weight 200 g\nBulk 200 cm³'
        click('#site button')
        click('#market-stock li:first-child .market-buy')
        click('#purchase-confirmation [value=no]')
        assert stock() == original
        click('#market-stock li:first-child .market-buy')
        click('#purchase-confirmation [value=yes]')
        wait_for(lambda: ready() and browser.script("return document.querySelector('#message').textContent") ==
                 'You cannot afford that item.', 'Reject unaffordable purchase')
        assert stock() == original
        history = browser.script("return Array.from(document.querySelectorAll('#description p'), e=>e.textContent)")
        assert history[-1] == 'You cannot afford that item.' and 'Name updated.' in history, history
        previous = set(browser.directory.glob('*.sav'))
        click('#save-character')
        browser.download(previous).rename(save)
        for action in [59, 80] * 16:
            click(f'[data-action="{action}"]')
            wait_for(ready, 'Rest at full health')
        assert browser.script("return document.querySelectorAll('#description p').length") == 30
        assert not browser.script("return document.querySelector('#message-history').textContent.includes('Name updated.')")
        restored = stock()
        # Use only the original fresh inventory and proceeds in this branch.
        click('#inventory')
        for key in ('\ue004', '\ue004'):
            browser.command('WebDriver:ElementSendKeys', {
                'id': browser.element('css selector', ':focus'), 'text': key})
        for _ in range(browser.script("return document.querySelectorAll('#equipment li').length")):
            if browser.script("return !!document.activeElement.querySelector('.market-sell')"):
                break
            browser.command('WebDriver:ElementSendKeys', {
                'id': browser.element('css selector', ':focus'), 'text': 'j'})
        for selector in ('#equipment li:focus', '#equipment .market-sell:focus'):
            browser.command('WebDriver:ElementSendKeys', {
                'id': browser.element('css selector', selector), 'text': '\ue007'})
        click('#purchase-confirmation [value=no]')
        assert stock() == restored
        click('#equipment .market-sell')
        click('#purchase-confirmation [value=yes]')
        wait_for(lambda: ready() and stock()[4] == 'Carrying 12,000 with 0 in the bank.', 'Sell equipped amulet')
        assert len(stock()[1]) == 16
        click('#market-stock li:first-child .market-buy')
        click('#purchase-confirmation [value=yes]')
        wait_for(lambda: ready() and stock()[4] == 'Carrying 11,560 with 0 in the bank.', 'Buy with sale proceeds')
        assert 'Potion of Levitation' in browser.script("return document.querySelector('#bag').textContent")

        click('#inventory')
        browser.command('WebDriver:ElementSendKeys', {'id': browser.element('css selector', '#free-hand li'), 'text': '\ue004'})
        browser.command('WebDriver:ElementSendKeys', {'id': browser.element('css selector', '#bag li:focus'), 'text': '\ue008\ue007'})
        assert 'Potion of Levitation' in browser.script("return document.querySelector('#site[open] h2').textContent")
        assert browser.script("return document.querySelector('#site p').textContent") == 'Weight 200 g\nBulk 200 cm³'
        click('#site button')

        before = clock_tick()
        click('#bag .hand-transfer')
        wait_for(lambda: ready() and browser.script("return !!document.querySelector('#free-hand .hand-transfer')"), 'Hold potion')
        assert clock_tick() == before + 100
        assert browser.script("return document.querySelector('#bag').textContent") == 'Empty'
        previous = set(browser.directory.glob('*.sav'))
        click('#save-character')
        browser.download(previous).rename(held)
        return restored
    else:
        browser.command('WebDriver:ElementSendKeys', {
            'id': browser.element('css selector', '#load-save'), 'text': str(save)})
        click('#load-character')
        wait_for(ready, 'Reload market')
        check_character_details()
        restored = stock()
        click('[data-action="5"]')
        wait_for(ready, 'Leave market')
        assert stock()[2]
        click('[data-action="1"]')
        wait_for(ready, 'Revisit market')
        assert stock() == restored

        click('#new-character')
        browser.command('WebDriver:ElementSendKeys', {
            'id': browser.element('css selector', '#load-save'), 'text': str(held)})
        click('#load-character')
        wait_for(ready, 'Reload held potion')
        held_tick = clock_tick()
        assert browser.script("return document.querySelector('#bag').textContent") == 'Empty'
        assert 'Potion of Levitation' in browser.script("return document.querySelector('#free-hand').textContent")
        click('#free-hand .hand-transfer')
        wait_for(lambda: ready() and browser.script("return !!document.querySelector('#bag .hand-transfer')"), 'Stow potion')
        assert clock_tick() == held_tick + 50
        assert browser.script("return document.querySelector('#free-hand').textContent") == 'Empty'

        for steps, title in [('5577777111111117777777711177', 'Geirmund the Sage'),
                             ('3311111111117', "Olaf's Junk Store")]:
            for action in steps:
                click(f'[data-action="{action}"]')
                wait_for(ready, 'Walk to outlying shop')
            assert stock()[0] == title and not stock()[2] and not stock()[1]
        click('#bag .market-sell')
        click('#purchase-confirmation [value=yes]')
        wait_for(lambda: ready() and stock()[4] == 'Carrying 11,585 with 0 in the bank.', 'Sell potion at junk store')
        assert not stock()[1]

        # Separate synthetic balance fixture. The original download remains untouched.
        funded = save.with_name('funded.sav')
        data = bytearray(save.read_bytes())
        bank = int.from_bytes(data[12:14], 'little') + 25
        data[bank:bank+4] = (500).to_bytes(4, 'little')
        funded.write_bytes(data)
        click('#new-character')
        assert browser.script("return document.querySelectorAll('#message-history').length===1 && !document.querySelector('#message-history').childElementCount")
        browser.command('WebDriver:ElementSendKeys', {
            'id': browser.element('css selector', '#load-save'), 'text': str(funded)})
        click('#load-character')
        wait_for(lambda: ready() and '500 in the bank' in stock()[4], 'Load funded purchase fixture')
        click('#market-stock li:first-child .market-buy')
        click('#purchase-confirmation [value=yes]')
        wait_for(lambda: ready() and '60 in the bank' in stock()[4], 'Pay for potion')
        assert len(stock()[1]) == 14
        assert 'Potion of Levitation' in browser.script("return document.querySelector('#bag').textContent")
        click('#bag .market-sell')
        click('#purchase-confirmation [value=no]')
        assert len(stock()[1]) == 14
        click('#bag .market-sell')
        click('#purchase-confirmation [value=yes]')
        wait_for(lambda: ready() and stock()[4] == 'Carrying 240 with 60 in the bank.', 'Sell potion')
        assert len(stock()[1]) == 15
        assert browser.script("return document.querySelector('#bag').textContent") == 'Empty'
        return restored
    return stock()


def check_site_actions(browser, folder, base):
    path = folder / 'corridor.sav'
    path.write_bytes(gzip.decompress((Path(__file__).parent / 'fixtures/shade-corridor8.sav.gz').read_bytes()))

    def load(path):
        browser.click('css selector', '#new-character')
        browser.command('WebDriver:ElementSendKeys', {
            'id': browser.element('css selector', '#load-save'), 'text': str(path)})
        browser.click('css selector', '#load-character')

    def press(key):
        browser.command('WebDriver:ElementSendKeys', {
            'id': browser.element('css selector', '#scene'), 'text': key})

    load(path)

    def at(tick):
        return browser.script(f"""return !document.querySelector('#save-character').disabled &&
            document.querySelector('#clock').textContent==='Clock {tick}'""")

    wait_for(lambda: at(10301), 'Load Level 8 corridor')
    def run_until_blocked(key, tick, position):
        press('\ue008' + key)
        wait_for(lambda: at(tick) and browser.script(
            "return document.querySelector('#message').textContent==='Movement blocked.'"), 'Stop running')
        assert browser.script("return document.querySelector('#position').textContent") == position

    run_until_blocked('l', 10301, 'Column 24, row 22')
    run_until_blocked('k', 10401, 'Column 24, row 18')
    load(path)
    wait_for(lambda: at(10301), 'Reload Level 8 corridor')
    for command, tick in [('o', 10351), ('c', 10401)]:
        for key in (command, '6', '\ue007'):
            press(key)
        wait_for(lambda: at(tick), 'Operate east door')
        assert browser.script("return document.querySelector('#position').textContent") == 'Column 24, row 22'
        assert not browser.script("return document.querySelector('#message').textContent.trim()")

    path = folder / 'slow9.sav'
    path.write_bytes(gzip.decompress((Path(__file__).parent / 'fixtures/shade-slow9.sav.gz').read_bytes()))
    load(path)
    wait_for(lambda: at(21351), 'Load Level 9 trap')

    press('d')
    assert browser.script("return document.querySelector('#target-cursor').textContent") == 'Column 23, row 42'
    press('\ue00c')
    press('s')
    wait_for(lambda: at(21951), 'Search for northwest trap')
    assert 'You find a trap!' in browser.script("return document.querySelector('#message').textContent")
    press('d')
    assert browser.script("return document.querySelector('#target-cursor').textContent") == 'Column 22, row 41'
    press('\ue00c')
    run_until_blocked('y', 21951, 'Column 23, row 42')

    load(path)
    wait_for(lambda: at(21351), 'Reload original Level 9 trap')
    for key in ('d', '7', '\ue007'):
        press(key)
    wait_for(lambda: at(21951), 'Disarm northwest trap')
    assert browser.script("return document.querySelector('#message').textContent") == 'You disarmed the trap.'


    # CASTLE2 segment 19 at 00e4, spell 18 with Acid resistance already queued.
    for fixture, tick, mana, rng, digest in [
        ('marble1245', 135459, 'Mana 10/22', '698c53e2',
         'ab7832046ad8c8856920bdf4171ca5d4c260ee72f74a205b38fc11ead3fd94b8'),
        ('plate1297', 136467, 'Mana 11/24', '9282065b',
         'f46cece4d0c27353b1a52a88c79a35622e09a0536f8f73664a2bd36432c66b69'),
    ]:
        path = folder / (fixture + '.sav')
        path.write_bytes(gzip.decompress((Path(__file__).parent / f'fixtures/shade-{fixture}.sav.gz').read_bytes()))
        load(path)
        wait_for(lambda: at(tick - 50), 'Load Level 26 before Resist Fire')
        browser.click('css selector', '[aria-label="Cast Resist Fire"]')
        wait_for(lambda: at(tick), 'Cast Resist Fire')
        assert browser.script("return document.querySelector('#message').textContent") == 'You feel more resistant to Fire!'
        previous = set(browser.directory.glob('*.sav'))
        browser.click('css selector', '#save-character')
        saved = browser.download(previous)
        stream = saved.read_bytes()
        start = int.from_bytes(stream[12:14], 'little')
        assert stream[start+60:start+64].hex() == rng
        count = int.from_bytes(stream[start+76:start+78], 'little')
        assert sum(stream[i+2:i+10] == bytes.fromhex('2300ffff00000000')
                   for i in range(start+80, start+80+10*count, 10)) == 1
        load(saved)
        wait_for(lambda: at(tick), 'Reload Level 26 with Resist Fire')
        assert browser.script("return document.querySelector('#mana').textContent") == mana
        restored = api.request(base, '/api/2/games/load', stream, 'application/octet-stream')['state']
        assert hashlib.sha256(base64.b64decode(restored['map'])).hexdigest() == digest


    # Obtain the original Fire book, then vary only the spell on disposable copies.
    source = gzip.decompress((Path(__file__).parent / 'fixtures/shade-withdraw542.sav.gz').read_bytes())
    game = api.request(base, '/api/2/games/load', source, 'application/octet-stream')
    route = '/api/2/games/' + game['id']
    for action in (7, 7, 7, 5):
        api.request(base, route + '/move', {'action': action})
    api.request(base, route + '/items/get', {})
    original = api.request(base, route + '/save', binary_response=True)
    check_dungeon_expiry(base, original)
    book = original.index(bytes.fromhex('0201100e000000005402110068100000120000000000'))
    assert book < int.from_bytes(original[12:14], 'little')
    # Original Level 6 potion, plus a controlled Level 27 substitution for the book.
    north = gzip.decompress((Path(__file__).parent / 'fixtures/shade-north6.sav.gz').read_bytes())
    potion = bytes.fromhex('010a2003000000005402110064100000280010000000')
    assert potion in north
    # Level 27 consumables replayed from this turn in CASTLE2 at 1050:1538.
    resistances = {
        'Fire': bytes.fromhex('0112dc05000000005402320023907800ffff0000000023100000010000000000'),
        'Cold': bytes.fromhex('0113dc05000000005402320024907800ffff0000000024100000010000000000'),
        'Lightning': bytes.fromhex('0114dc05000000005402320025907800ffff0000000025100000010000000000'),
        'Acid': bytes.fromhex('0115dc05000000005402320026907800ffff0000000026100000010000000000'),
        'Fear': bytes.fromhex('0116dc05000000005402320027907800ffff0000000027100000010000000000'),
    }
    visibility = {
        'blindness': ('01039001000000005402320066907800ffff0000000066100000010000000000', '000000000000', 102),
        'true-sight': ('0109d007000000005402320049907800ffff0000000049100000010000000000', '000000000100', 73),
        'invisibility': ('010dd007000000005402320047907800ffff0000000047100000010000000000', '010000000000', 71),
    }
    for name, record, tick, hp, messages, rng, digest in [
        ('north', None, 3551, 'Health 6/11', ['You feel healthier!', 'The Goblin hits you!', 'The Goblin hits you!'],
         'e3dd6081', '915f3b7fc5a6c972f9654482a3043b316da73e39de412f70484cba5a38248279'),
        ('heal', potion, 108783, 'Health 39/39', ['You feel healthier!'],
         '3dbe2f0e', 'b5b7658aaa23fd765525c81ce71487111effe54003d28c88fc24c0a9ea6bd889'),
        ('quadrant', bytes.fromhex('0212080700000000540211003a100000010000000000'),
         108783, 'Health 38/39', ['You feel knowledgable!'], '3dbe2f0e',
         'ca9a6a9ba5fcde3b8325000bda3c61e07e47c0f104818c70016ec6c975cbd3d7'),
        ('level', bytes.fromhex('0226c40900000000540211003a100000020000000000'),
         108783, 'Health 38/39', ['You feel knowledgable!'], '3dbe2f0e',
         '26f00a8b5e5c330f79e99e8aae186fce47ba5bab35a473ecee922fec79532012'),
        ('objects-potion', bytes.fromhex('0105e80300000000540211005c100000010000000000'),
         108783, 'Health 38/39', ['You sense objects'], '3dbe2f0e',
         '4b61b71d523d72a5655a4ce2080ae1919039effb6c107065fa7d10c34ebcab77'),
        ('objects-scroll', bytes.fromhex('0207e80300000000540211005c100000000000000000'),
         108783, 'Health 38/39', ['You sense objects'], '3dbe2f0e',
         '4b61b71d523d72a5655a4ce2080ae1919039effb6c107065fa7d10c34ebcab77'),
        ('traps-potion', bytes.fromhex('0108e80300000000540211005f100000010000000000'),
         108783, 'Health 38/39', ['You sense traps'], '4b42433a',
         '7cab43fe58f78fb05318b47bc3c257db2cc4ca0a9a59929aa67721c6c92afb3b'),
        ('traps-scroll', bytes.fromhex('0209e803000000005402110069100000090000000000'),
         108783, 'Health 38/39', ['You sense traps'], '4b42433a',
         '7cab43fe58f78fb05318b47bc3c257db2cc4ca0a9a59929aa67721c6c92afb3b'),
        *((name, bytes.fromhex(item), 108783, 'Health 38/39', [], '3dbe2f0e',
           'b5b7658aaa23fd765525c81ce71487111effe54003d28c88fc24c0a9ea6bd889')
          for name, (item, _, _) in visibility.items()),
        *((element, item, 108783, 'Health 38/39', [f'You feel more resistant to {element}!'],
           '3dbe2f0e', 'b5b7658aaa23fd765525c81ce71487111effe54003d28c88fc24c0a9ea6bd889')
          for element, item in resistances.items()),
        ('phase-door', bytes.fromhex('02065802000000005402110069100000040000000000'),
         108783, 'Health 38/39', [], '3dbe2f0e',
         'b5b7658aaa23fd765525c81ce71487111effe54003d28c88fc24c0a9ea6bd889'),
        ('teleport-target', bytes.fromhex('02100000000000005402110069100000060000000000'),
         108783, 'Health 38/39', ['You feel clairvoyant!'], '3dbe2f0e',
         '6fd5aca36e7757c76c28b9651276918acb19a31980ba1d0cb8db5d28ae20fdb1'),
        ('teleport-cancel', bytes.fromhex('02100000000000005402110069100000060000000000'),
         108683, 'Health 38/39', ['Command Aborted.'], '7a07f819',
         'bdb7a4c9b6c159ffd55962558b0b95f0d5808ac7f6f3fc063c41747a5b84c299'),
        ('water', bytes.fromhex('01000000000000005000100000000000000000000000'),
         108783, 'Health 38/39', ['Nothing happens...'], '3dbe2f0e',
         'b5b7658aaa23fd765525c81ce71487111effe54003d28c88fc24c0a9ea6bd889'),
        ('levitation-potion', bytes.fromhex('0101900100000000540232003e907800ffff000000003e100000010000000000'),
         108783, 'Health 38/39', ['You float into the air!'], '3dbe2f0e',
         'b5b7658aaa23fd765525c81ce71487111effe54003d28c88fc24c0a9ea6bd889'),
        ('levitation-scroll', bytes.fromhex('020b90010000000054021100691000000b0000000000'),
         108783, 'Health 38/39', ['You float into the air!'], '3dbe2f0e',
         'b5b7658aaa23fd765525c81ce71487111effe54003d28c88fc24c0a9ea6bd889'),
        ('speed', bytes.fromhex('010fd00700000000540232003c907800ceff000000003c100000320000000000'),
         108749, 'Health 38/39', ['You feel faster'], 'e1a57d68',
         'ec7c404d71ec8015d482afe69c29e43976830203219777e441870ee4410a0783'),
        ('fast-shield', bytes.fromhex('02049001000000005402110069100000050000000000'),
         108749, 'Health 38/39', ['You feel protected!'], 'e1a57d68',
         'ec7c404d71ec8015d482afe69c29e43976830203219777e441870ee4410a0783'),
        ('shield', bytes.fromhex('02049001000000005402110069100000050000000000'),
         108783, 'Health 38/39', ['You feel protected!'], '3dbe2f0e',
         'b5b7658aaa23fd765525c81ce71487111effe54003d28c88fc24c0a9ea6bd889'),
        ('monsters-potion', bytes.fromhex('0104e80300000000540232005d907800ffff000000005d100000010000000000'),
         108783, 'Health 38/39', ['You sense monsters'], '3dbe2f0e',
         'b5b7658aaa23fd765525c81ce71487111effe54003d28c88fc24c0a9ea6bd889'),
        ('monsters-scroll', bytes.fromhex('0208e803000000005402110069100000080000000000'),
         108783, 'Health 38/39', ['You sense monsters'], '3dbe2f0e',
         'b5b7658aaa23fd765525c81ce71487111effe54003d28c88fc24c0a9ea6bd889'),
    ]:
        path = folder / f'{name}.sav'
        data = bytearray(north if record is None else original[:book] + record + original[book+22:])
        if name == 'fast-shield':
            data[172:174] = (150).to_bytes(2, 'little')
        if record and len(record) != 22:
            # The longer potion shifts both header offsets and the nested level cache table.
            shift = len(record) - 22
            table = int.from_bytes(original[28:32], "little") + shift
            for offset in (*range(12, 36, 4), *range(table, table + 29 * 4, 4)):
                value = int.from_bytes(data[offset:offset+4], "little")
                if value:
                    data[offset:offset+4] = (value + shift).to_bytes(4, "little")
        path.write_bytes(data)
        load(path)
        wait_for(lambda: at(3451 if record is None else 108683), f'Load {name}')
        browser.click('css selector', '#bag .use-item')
        if name.startswith('teleport-'):
            wait_for(lambda: browser.script("return !document.querySelector('#cancel-target').hidden && "
                                            "!document.querySelector('#cancel-target').disabled"), 'Scroll target')
            assert browser.script("return document.querySelector('#save-character').disabled")
            if name == 'teleport-target':
                press('6')
                press('6')
                press('\ue007')
            else:
                press('\ue00c')
        wait_for(lambda: at(tick), f'Use {name}')
        assert browser.script("return document.querySelector('#health').textContent") == hp
        assert browser.script("return document.querySelector('#message').textContent").strip().splitlines() == messages
        previous = set(browser.directory.glob('*.sav'))
        browser.click('css selector', '#save-character')
        stream = browser.download(previous).read_bytes()
        start = int.from_bytes(stream[12:14], 'little')
        assert stream[start+60:start+64].hex() == rng
        if name in ('shield', 'fast-shield'):
            # CASTLE2 inserts Shield between pending Acid resistance expirations.
            assert stream[166:168] == bytes.fromhex('0600')
            assert stream[start+76:start+78] == bytes.fromhex('2200')
            assert hashlib.sha256(stream[start+80:start+420]).hexdigest() == 'aac886c696754781775c610d4b3c7f810e52b844aa7922cfdee4a8c3434e7a92'
        if name in visibility or name in resistances or name == 'speed' or name.startswith(('monsters-', 'levitation-')):
            # CASTLE2 appends the new effect after 33 pending entries, using relative times.
            old = int.from_bytes(original[12:14], 'little')
            if name in visibility:
                _, counters, effect = visibility[name]
                assert stream[372:378].hex() == counters
                assert stream[start+410:start+420] == bytes([18, 0, effect, 0, 255, 255, 0, 0, 0, 0])
            elif name in resistances:
                index = list(resistances).index(name)
                counters = bytearray.fromhex('00000000000022000000')
                counters[2 * index] += 1
                assert stream[336:346] == counters
                assert stream[start+410:start+420] == bytes([18, 0, 35 + index, 0, 255, 255, 0, 0, 0, 0])
            elif name.startswith('levitation-'):
                assert stream[358:360] == bytes.fromhex('0100')
            elif name == 'speed':
                assert stream[172:176] == bytes.fromhex('96006400')
            else:
                assert stream[378:380] == bytes.fromhex('0100')
            assert stream[start+76:start+78] == bytes.fromhex('2200')
            assert stream[start+80:start+410] == original[old+80:old+410]
            expected = {'speed': '12003c00ceff00000000', 'monsters-potion': '12005d00ffff00000000',
                        'monsters-scroll': '03005d00ffff00000000', 'levitation-potion': '12003e00ffff00000000',
                        'levitation-scroll': '03003e00ffff00000000'}
            if name in expected:
                assert stream[start+410:start+420].hex() == expected[name]
        loaded = api.request(base, '/api/2/games/load', stream, 'application/octet-stream')
        restored = loaded['state']
        if name == 'phase-door':
            assert (restored['x'], restored['y']) == (3, 32)
            assert stream[180:184].hex() == '2003220c'
        assert not restored['bag'] and restored['clock'] == tick
        assert hashlib.sha256(base64.b64decode(restored['map'])).hexdigest() == digest

        if name.startswith('teleport-'):
            # Poison damage coincides with Acid protection expiring. Neither interrupts Search.
            searched = api.request(base, '/api/2/games/' + loaded['id'] + '/move', {'action': 42})['state']
            assert searched['clock'] == tick + 600 and searched['health'] == 37
            expected_map = ('55bc27a893bb412009adaddaeb4229ba77ed8bebdb52b1e9ac017ae264d604e9'
                            if name == 'teleport-target' else
                            '6630b3dc68744820202a3bac5615aee01e74f524ceb70c5824c6e9263fb61ed9')
            assert hashlib.sha256(base64.b64decode(searched['map'])).hexdigest() == expected_map
            press('6')
            wait_for(lambda: at(tick + 25), 'Move east after scroll')
            assert browser.script("return document.querySelector('#position').textContent") == 'Column 13, row 34'

    # The unmodified Level 27 save has two poison entries and active Acid resistance.
    effects = int.from_bytes(original[32:36], 'little')
    assert original[effects+2:effects+6] == bytes.fromhex('02000200')
    assert all(original[effects+i:effects+i+2] == bytes.fromhex('2000') for i in (8, 18))
    for record in ('010bdc05000000005402110078100000010000000000',
                   '020fdc05000000005402110078100000000000000000'):
        path = folder / f'cure-{record[:2]}.sav'
        path.write_bytes(original[:book] + bytes.fromhex(record) + original[book+22:])
        load(path)
        wait_for(lambda: at(108683), 'Load controlled poison cure')
        browser.click('css selector', '#bag .use-item')
        wait_for(lambda: at(108783), 'Neutralize poison')
        assert browser.script("return document.querySelector('#message').textContent") == 'Your body feels purged of toxins'
        previous = set(browser.directory.glob('*.sav'))
        browser.click('css selector', '#save-character')
        stream = browser.download(previous).read_bytes()
        assert stream[int.from_bytes(stream[32:36], 'little'):] == bytes(4)
        start = int.from_bytes(stream[12:14], 'little')
        assert stream[start+60:start+74].hex() == '3dbe2f0e01002600ffff00000000'
        assert stream[342:344] == original[342:344] == bytes.fromhex('2200')
        restored = api.request(base, '/api/2/games/load', stream, 'application/octet-stream')['state']
        assert not restored['bag'] and restored['health'] == 38
        assert hashlib.sha256(base64.b64decode(restored['map'])).hexdigest() == 'b5b7658aaa23fd765525c81ce71487111effe54003d28c88fc24c0a9ea6bd889'

    # Replay both CASTLE2 branches from the same turn, carrying the loss into the cure.
    attributes = original[128:148]
    for record, message, strength, modifier in [
        ('01220000000000005402110004100000fcff04000000', 'You feel weaker!', 56, 252),
        ('0117a00f00000000540211006e100000010000000000', 'You feel stronger!', 60, 0),
    ]:
        copy = bytearray(original)
        copy[128:148] = attributes
        copy[book:book+22] = bytes.fromhex(record)
        path = folder / f'strength-{strength}.sav'
        path.write_bytes(copy)
        load(path)
        wait_for(lambda: at(108683), 'Load controlled Strength potion')
        browser.click('css selector', '#bag .use-item')
        wait_for(lambda: at(108783), 'Use Strength potion')
        assert browser.script("return document.querySelector('#message').textContent") == message
        previous = set(browser.directory.glob('*.sav'))
        browser.click('css selector', '#save-character')
        stream = browser.download(previous).read_bytes()
        attributes = stream[128:148]
        expected = bytearray(original[128:148])
        expected[4], expected[8] = strength, modifier
        assert attributes == expected
        start = int.from_bytes(stream[12:14], 'little')
        assert stream[start+60:start+64].hex() == '3dbe2f0e'
        restored = api.request(base, '/api/2/games/load', stream, 'application/octet-stream')['state']
        assert not restored['bag'] and base64.b64decode(restored['attributes']) == attributes[:8]
        assert hashlib.sha256(base64.b64decode(restored['map'])).hexdigest() == 'b5b7658aaa23fd765525c81ce71487111effe54003d28c88fc24c0a9ea6bd889'

    # Controlled mana cases replayed through CASTLE2 1050:1538, including overdraw.
    for record, before, after in [
        ('010cd0070000000054021100721000001e000c000000', 5, 20),
        ('0111b80b0000000054021100721000003c0019000000', 50, 50),
        ('011c8813000000005402110072100000640028000000', -8, 50),
    ]:
        copy = bytearray(original)
        copy[book:book+22] = bytes.fromhex(record)
        copy[152:156] = before.to_bytes(2, 'little', signed=True) + (50).to_bytes(2, 'little')
        path = folder / f'mana-{before}.sav'
        path.write_bytes(copy)
        load(path)
        wait_for(lambda: at(108683), 'Load mana potion')
        browser.click('css selector', '#bag .use-item')
        wait_for(lambda: at(108783), 'Drink mana potion')
        assert browser.script("return document.querySelector('#message').textContent") == 'You feel full of mystic power!'
        assert browser.script("return document.querySelector('#mana').textContent") == f'Mana {after}/50'
        previous = set(browser.directory.glob('*.sav'))
        browser.click('css selector', '#save-character')
        stream = browser.download(previous).read_bytes()
        start = int.from_bytes(stream[12:14], 'little')
        assert stream[start+60:start+64].hex() == '3dbe2f0e'
        restored = api.request(base, '/api/2/games/load', stream, 'application/octet-stream')['state']
        assert not restored['bag'] and restored['mana'] == after
        assert hashlib.sha256(base64.b64decode(restored['map'])).hexdigest() == 'b5b7658aaa23fd765525c81ce71487111effe54003d28c88fc24c0a9ea6bd889'

    for index, element in enumerate(('Fire', 'Cold', 'Lightning'), 18):
        copy = bytearray(original)
        copy[book+16] = index
        path = folder / f'{element}.sav'
        path.write_bytes(copy)
        load(path)
        wait_for(lambda: at(108683), 'Load unread book')
        selector = f'[aria-label="Cast Resist {element}"]'
        assert not browser.script(f"return !!document.querySelector('{selector}')")
        browser.click('css selector', '#bag .use-item')
        wait_for(lambda: at(108783), 'Read book')
        assert browser.script("return document.querySelector('#message').textContent") == f'You learn the spell of Resist {element}'
        assert browser.script("return document.querySelector('#bag').textContent") == 'Empty'
        previous = set(browser.directory.glob('*.sav'))
        browser.click('css selector', '#save-character')
        saved = browser.download(previous)
        stream = saved.read_bytes()
        start = int.from_bytes(stream[12:14], 'little')
        assert stream[start+60:start+64].hex() == '3dbe2f0e'
        restored = api.request(base, '/api/2/games/load', stream, 'application/octet-stream')['state']
        assert hashlib.sha256(base64.b64decode(restored['map'])).hexdigest() == 'b5b7658aaa23fd765525c81ce71487111effe54003d28c88fc24c0a9ea6bd889'
        load(saved)
        wait_for(lambda: at(108783), 'Reload learned spell')
        browser.click('css selector', selector)
        wait_for(lambda: at(108833), 'Cast learned spell')
        assert f'You feel more resistant to {element}!' in browser.script("return document.querySelector('#message').textContent")


def check_dungeon_expiry(base, original):
    # A single effect expires on a north step starting five ticks before day rollover.
    landing = gzip.decompress((Path(__file__).parent / 'fixtures/shade-live27.sav.gz').read_bytes())
    offset = int.from_bytes(landing[12:14], 'little')
    assert landing[offset+64:offset+76] == bytes(12)
    # CASTLE2 segment 4 at 04a4, command 42. Replace the first of 34 Acid effects only.
    start = int.from_bytes(original[12:14], 'little')
    assert original[start+64:start+70].hex() == '01002600ffff' and original[342] == 34
    for effect, counter, notice in [
        (62, 358, 'You float gently to the ground'),
        (93, 378, 'You can no longer sense monsters'),
        (71, 372, None), (73, 376, None), (102, None, None),
        (60, 172, 'You feel slower'),
    ]:
        single = bytearray(landing)
        single[offset+8:offset+11] = bytes([11, 4, 5])
        single[offset+64:offset+70] = bytes([1, 0, effect, 0, 206 if effect == 60 else 255, 255])
        if counter is not None:
            single[counter] += 50 if effect == 60 else 1
        game = api.request(base, '/api/2/games/load', single, 'application/octet-stream')
        route = '/api/2/games/' + game['id']
        step = api.request(base, route + '/move', {'action': 1})
        state = step['state']
        assert step['message'] == notice and (state['x'], state['y'], state['health']) == (5, 31, 11)
        assert state['clock'] == (30667 if effect == 60 else 30676)
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == 'd6cf81a75058ad5c346adb8cd7965dbe8f5ec7b7b713e9eab5f1b781c51ea7ed'
        saved = api.request(base, route + '/save', binary_response=True)
        assert saved[offset+60:offset+66].hex() == 'fb8a4acc0000'
        if counter is not None:
            assert saved[counter:counter+2] == landing[counter:counter+2]

        data = bytearray(original)
        data[342] -= 1
        data[start+66] = effect
        if counter is not None:
            data[counter] += 50 if effect == 60 else 1
        if effect == 60:
            data[start+68] = 0xce
        game = api.request(base, '/api/2/games/load', data, 'application/octet-stream')
        route = '/api/2/games/' + game['id']
        if effect == 60:
            first = api.request(base, route + '/move', {'action': 42})
            assert first['state']['clock'] == 109083 and not first['message']
        result = api.request(base, route + '/move', {'action': 42})
        state = result['state']
        assert result['message'].splitlines() == ([notice] if notice else []) + ['You feel less resistant to Acid!'] * 6
        assert state['clock'] == (109483 if effect == 60 else 109283) and state['health'] == 37
        digest = ('a67f2f72fe601dd780b84f93e8ec8001eec7ac8b84cd2e17a31f01f96a3be0b5' if effect == 60 else
                  '6630b3dc68744820202a3bac5615aee01e74f524ceb70c5824c6e9263fb61ed9')
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == digest
        saved = api.request(base, route + '/save', binary_response=True)
        assert saved[342:344].hex() == '1b00'
        if counter is not None:
            assert saved[counter:counter+2] == original[counter:counter+2]
        assert saved[start+60:start+64].hex() == ('f413ce88' if effect == 60 else '9d1f8494')
        assert saved[start+64:start+74].hex() == '02002600ffff00000000'
        assert saved[start+76:start+78].hex() == '1a00'


def check_level_eleven_landing(base):
    # CASTLE2 04:04a4. The dormant Frost Giant and pursuing thief are both due.
    save = gzip.decompress((Path(__file__).parent / 'fixtures/shade-landing11.sav.gz').read_bytes())
    for action, y, messages, digest in [
        (1, 42, ['You feel a tug on your purse'],
         '3f3ea5b3607535a6366df056c7ed63efbd0410c84b598d0167976f6849005f14'),
        (5, 44, ['You are barely missed by a dart!', 'The Gelatinous Glob missed you!',
                 'You feel a tug on your purse'],
         '9aed954eeed9e6b8c2980cdcc6ae028860cb867f7d2821fad7a9feb733a70844'),
    ]:
        game = api.request(base, '/api/2/games/load', save, 'application/octet-stream')
        route = '/api/2/games/' + game['id']
        result = api.request(base, route + '/move', {'action': action})
        state = result['state']
        assert result['message'].splitlines() == messages
        assert (state['x'], state['y'], state['clock'], state['health']) == (30, y, 23413, 3)
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == digest
        stream = api.request(base, route + '/save', binary_response=True)
        start = int.from_bytes(stream[12:14], 'little')
        assert stream[start+60:start+64].hex() == '2df4fe59'
        if action != 1:
            continue
        result = api.request(base, route + '/move', {'action': 1})
        state = result['state']
        assert result['message'].splitlines() == [
            'You trigger a hidden glyph!', 'You feel clumsier!', 'You lose  Dexterity']
        assert (state['x'], state['y'], state['clock'], state['health']) == (30, 41, 23450, 3)
        assert base64.b64decode(state['attributes']) == bytes([60, 60, 60, 50, 60, 60, 60, 33])
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == (
            'a7a402b8a1c29c153cf77e68b39b2a73954731534569455fdaaafd2f38206821')
        stream = api.request(base, route + '/save', binary_response=True)
        start = int.from_bytes(stream[12:14], 'little')
        assert stream[start+60:start+64].hex() == '2522e694'
        restored = api.request(base, '/api/2/games/load', stream, 'application/octet-stream')['state']
        assert restored['attributes'] == state['attributes'] and restored['map'] == state['map']


def check_level_thirteen_giant(base):
    # CASTLE2 04:04a4 synchronizes the sleeping Hill Giant at (46,6) to the world clock.
    save = gzip.decompress((Path(__file__).parent / 'fixtures/shade-landing13.sav.gz').read_bytes())
    for action, x, y, tick, digest in [
        (2, 28, 15, 25710, '87ef63d016e63de852bb35a06235355fa1b9f4b086dceeb80007ab2952f7509d'),
        (6, 26, 17, 25710, 'acd1a2435b77b899b87050b65c1d484b0405f9d9f00e9fbaf9affd1ccc95e092'),
        (42, 27, 16, 25723, 'e4d735eaefffb14809d5b041b599bc038920417d6de32d61c82b41a168e2e648'),
    ]:
        game = api.request(base, '/api/2/games/load', save, 'application/octet-stream')
        route = '/api/2/games/' + game['id']
        result = api.request(base, route + '/move', {'action': action})
        state = result['state']
        assert result['message'] == ('You are interrupted!' if action == 42 else None)
        assert (state['x'], state['y'], state['clock'], state['health']) == (x, y, tick, 1)
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == digest
        stream = api.request(base, route + '/save', binary_response=True)
        start = int.from_bytes(stream[12:14], 'little')
        assert stream[start+60:start+64].hex() == '6fffc998'
        giant = bytes.fromhex('0217370037002d3200000e000000') + tick.to_bytes(4, 'little')
        assert stream.count(giant + bytes.fromhex('020001ff062e')) == 1
        if action == 42:
            result = api.request(base, route + '/move', {'action': 42})
            state = result['state']
            assert result['message'].splitlines() == ['The Ice Elemental hits you!', 'You are interrupted!']
            assert (state['clock'], state['health'], state['deathReason']) == (25773, -14, 'Killed by an Ice Elemental')
            assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == (
                'd258c117c16de2f319e43bbf21318f9092d4eeb04cb5010cf5fd7a926830f177')


def check_shade_route(base, branch, suffix=None, *, dexterity=33):
    fixtures = Path(__file__).parent / 'fixtures'
    if branch in ('carryspell19', 'carryspell20', 'evadeblue20', 'diagtrap21', 'northspell22', 'trapspell23', 'trapspell24', 'eastspell25', 'eastspell27', 'flight27'):
        landing, steps = 'learned' + branch[-2:], (branch,)
    elif branch == 'back25':
        landing, steps = 'cloak26', (branch,)
    elif branch == 'pursuit26':
        landing, steps = 'upward27', (branch,)
    elif branch == 'westfog27':
        landing, steps = 'train27', (branch,)
    elif branch == 'statue27':
        landing, steps = 'firepath27', (branch,)
    elif branch == 'ridge27':
        landing, steps = branch, (branch,)
    elif branch.endswith(('13', '14', '15', '16', '17', '18', '19', '20', '21')):
        landing, steps = 'landing' + branch[-2:], (branch,)
    elif branch == 'pass12':
        landing, steps = 'pass12', (branch,)
    else:
        landing, steps = 'landing11', ('north11', branch)
    save = gzip.decompress((fixtures / f'shade-{landing}.sav.gz').read_bytes())
    game = api.request(base, '/api/2/games/load', save, 'application/octet-stream')
    route = '/api/2/games/' + game['id']
    if branch == 'back25':
        arrival = api.request(base, route + '/move', {'action': 9})
        assert arrival['state']['level'] == 25 and arrival['state']['clock'] == 94604
        assert arrival['message'].splitlines() == ['The Tunnel Wight touches you!', 'You feel weaker!', 'You resist the attack!']
    for name in steps:
        turns = json.loads(gzip.decompress((fixtures / f'shade-{name}.json.gz').read_bytes()))
        if suffix is not None:
            assert (name, turns[-2]['clock']) in (('giant13', 27969), ('search13', 27342))
            turns = turns[:-1] + suffix
        for turn in turns:
            if turn['action'] is None:
                result = api.request(base, route + '/spells/cast', {'index': 4, 'continueOverdraw': turn['mana'] < 0})
            else:
                result = api.request(base, route + '/move', {'action': turn['action']})
            if name == 'north11':
                continue
            state = result['state']
            assert (result['message'] or '').splitlines() == turn['messages']
            assert all(state[key] == turn[key] for key in ('x', 'y', 'health', 'mana', 'clock')), turn
            assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == turn['map'], (branch, turn["clock"])
            if branch == 'westfog27' and turn['clock'] == 86754:
                check_cold_ball_passage(base, api.request(base, route + '/save', binary_response=True), turns[18:-1])
            if branch == 'loot21':
                if turn['clock'] == 58794:
                    check_fireball_scroll(base, api.request(base, route + '/save', binary_response=True), turns[63:])
                expected = {61369: 'Large Bag', 62169: 'Suit of Leather Armor', 62219: 'A Scroll', 62269: 'A Scroll'}
                if turn['clock'] in expected:
                    assert [item['name'] for item in state['ground']] == [expected[turn['clock']]]
            if turn['health'] <= 0:
                killer = {'westfog27': 'an Abyss Fiend', 'statue27': 'an Animated Marble Statue', 'diagtrap21': 'an acid trap', 'frost21': 'a Frost Giant', 'ice21': 'an Ice Devil', 'gate21': 'an Ice Devil', 'air21': 'an Air Elemental', 'green21': 'an Ancient Green Dragon', 'water21': 'a Water Elemental',
                          'carryspell20': 'a Young Adult Blue Dragon', 'walk20': 'Rungnir, The Stone Giant King', 'stone20': 'Rungnir, The Stone Giant King', 'red20': 'a Very Old Red Dragon', 'sleep19': 'a Horned Devil', 'red19': 'an Ancient Red Dragon', 'devil19': 'a Spiked Devil', 'glyph18': 'a glyph of warding', 'spectre16': 'a Spectre', 'wolf15': 'a White Wolf', 'wolf14': 'a Wolf-Man', 'giant13': 'a Hill Giant', 'glob13': 'a Gelatinous Glob',
                          'para13': 'a Gelatinous Glob', 'search13': 'a Gelatinous Glob',
                          'roll13': 'a Gelatinous Glob',
                          'dragon13': 'an Adult Green Dragon', 'bear13': 'a Bear-Man'}[branch]
                assert state['deathReason'] == 'Killed by ' + killer
                return
            stream = api.request(base, route + '/save', binary_response=True)
            start = int.from_bytes(stream[12:14], 'little')
            assert stream[start+60:start+64].hex() == turn['rng'], (turn['clock'], stream[start+60:start+64].hex(), turn['rng'])
    if branch == 'bookpath19':
        check_sleep_monster(base, route)
    if branch == 'loot21':
        check_return_rune(base, route)
    restored = api.request(base, '/api/2/games/load', stream, 'application/octet-stream')['state']
    intelligence = 59 if branch == 'wraith11' else 60
    strength = 59 if branch == 'back25' else 60
    assert base64.b64decode(restored['attributes']) == bytes([60, 60, 60, 50, strength, intelligence, 60, dexterity])
    assert (restored['mana'], restored['health']) == (turn['mana'], turn['health'])
    assert restored['map'] == state['map'] and restored['clock'] == turn['clock']


def check_sleep_monster(base, route):
    book, = api.request(base, route + '/items/get', {})['state']['bag']
    for action in (4, 3, 5, 5, 4, 1, 4, 7, 5, 5, 5, 4, 4):
        api.request(base, route + '/move', {'action': action})
    learned = api.request(base, route + '/items/use', {'handle': book['handle']})['state']
    assert (learned['clock'], learned['health'], learned['mana']) == (55219, 2, 4)
    stream = api.request(base, route + '/save', binary_response=True)
    # CASTLE2 1090:00e4 followed by the target dispatcher, from the Firefox spellbook save.
    for target in (None, (34, 24), (31, 20), (34, 32)):
        game = api.request(base, '/api/2/games/load', stream, 'application/octet-stream')
        path = '/api/2/games/' + game['id']
        if target == (31, 20):
            for _ in range(2):
                api.request(base, path + '/move', {'action': 8})
        if target == (34, 32):
            for action in [4] + [5] * 7:
                api.request(base, path + '/move', {'action': action})
        declined = api.request(base, path + '/spells/cast', {'index': 23, 'continueOverdraw': False})['state']
        assert declined['mana'] == 4 and not declined['targeting']
        pending = api.request(base, path + '/spells/cast', {'index': 23, 'continueOverdraw': True})['state']
        assert pending['mana'] == -2 and pending['targeting'] == 'sleep-monster'
        if target is None:
            result = api.request(base, path + '/spells/cancel', {})
            assert result['messages'] == ['Command Aborted.']
            assert result['state']['clock'] == 55219 and result['state']['mana'] == -2
            continue
        result = api.request(base, path + '/spells/target', dict(zip(('x', 'y'), target)))
        state = result['state']
        assert not state['targeting'] and state['mana'] == -2
        if target == (34, 32):
            assert result['messages'] == ['You see the Ancient Red Dragon fall asleep!']
            assert (state['clock'], state['health']) == (55469, 2)
            digest = '03ade9a9510a55a0bd26c7693bb495ad6462cd587243b08463294055fa75022c'
            saved = api.request(base, path + '/save', binary_response=True)
            start = int.from_bytes(saved[12:14], 'little')
            assert saved[start+60:start+64].hex() == '7dd15374'
            header = bytes.fromhex('add800000a008c00')
            assert saved.count(header) == 1
            # Separate CASTLE2 rollover probe with one day left and two ticks to midnight.
            expiry = bytearray(saved)
            expiry[saved.index(header)+4] = 1
            expiry[start+8:start+11] = bytes([11, 4, 8])
            for data, message in ((saved, None), (bytes(expiry), 'You see the Ancient Red Dragon wake up!')):
                restored = api.request(base, '/api/2/games/load', data, 'application/octet-stream')
                step = api.request(base, '/api/2/games/' + restored['id'] + '/move', {'action': 1})
                assert step['message'] == message
                assert step['state']['health'] == (3 if message else 2)
                assert hashlib.sha256(base64.b64decode(step['state']['map'])).hexdigest() == (
                    '614600df5f1b72670bd2e1f0166467382c92265b91dad809fe3d201b7836d056')
        elif target == (31, 20):
            assert result['messages'] == ['The Horned Devil is immune to the attack!', 'The Horned Devil burns you!']
            assert (state['clock'], state['health']) == (55319, -12)
            digest = '524bc5cfe18dee5c25b47fd82a46d82c532e0310bd1373db6370d508731887fa'
        else:
            assert result['messages'] == [] and (state['clock'], state['health']) == (55269, 2)
            digest = '5fe7065a3776e73557a2fad26840d3c4dee54b66b71e13636e6ae4e07fc5af84'
            saved = api.request(base, path + '/save', binary_response=True)
            start = int.from_bytes(saved[12:14], 'little')
            assert saved[start+60:start+64].hex() == '8dce7cf8'
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == digest


def check_level25_arrow_trap(base):
    save = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-wight25.sav.gz').read_bytes())
    game = api.request(base, '/api/2/games/load', save, 'application/octet-stream')
    route = '/api/2/games/' + game['id']
    for action in (5, 3, 3, 3, 3, 3):
        api.request(base, route + '/move', {'action': action})
    # CASTLE2 04:04a4, hidden arrow trap at (24,9) and two revealed crossings.
    for tick, hp, rng, digest in (
        (96854, 8, '3c7e517e', '86e7fea5fc7ce50cb67cd4c76d9e3463db880909323f1ef11ad8acece2d704e0'),
        (96904, 3, '054c013a', '9ac4b3a802f033e8ba36e400c616c65e6bad7b64d4c15a707f2ea26050f4b1fe'),
        (96954, -1, None, '9ac4b3a802f033e8ba36e400c616c65e6bad7b64d4c15a707f2ea26050f4b1fe'),
    ):
        result = api.request(base, route + '/move', {'action': 3})
        state = result['state']
        assert result['message'] == 'You are hit by an arrow!'
        assert (state['clock'], state['health'], state['mana']) == (tick, hp, 4)
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == digest
        if hp > 0:
            stream = api.request(base, route + '/save', binary_response=True)
            start = int.from_bytes(stream[12:14], 'little')
            assert stream[start+60:start+64].hex() == rng
            game = api.request(base, '/api/2/games/load', stream, 'application/octet-stream')
            route = '/api/2/games/' + game['id']
            api.request(base, route + '/move', {'action': 7})
    assert state['deathReason'] == 'Killed by An arrow trap'


def check_wight_pursuit(base):
    save = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-earned25.sav.gz').read_bytes())
    game = api.request(base, '/api/2/games/load', save, 'application/octet-stream')
    route = '/api/2/games/' + game['id']
    for steps, targets in (
        ('1177777', [(4, 6), (5, 7)]),
        ('33333', [(8, 8), (9, 8), (10, 8)]),
        ('333333', [(14, 8), (15, 8), (16, 8), (17, 8)]),
    ):
        for step, action in enumerate(steps):
            turn = api.request(base, route + '/move', {'action': int(action)})
            if steps == '333333' and step == 0:
                assert turn['state']['clock'] == 96354
                scene = api.request(base, route + '/scene')
                draws = [op['resourceId'] for op in scene['operations'] if (op['x'], op['y']) == (384, 256)]
                assert draws == [37376, 11, 371] * 2, draws
        for x, y in targets:
            api.request(base, route + '/spells/cast', {'index': 3, 'continueOverdraw': False})
            result = api.request(base, route + '/spells/target', {'x': x, 'y': y})
            assert result['messages'][0] == 'The Magic Arrow hit the Tunnel Wight!'
    assert result['messages'][-1] == 'The Tunnel Wight is destroyed!'
    state = result['state']
    assert (state['clock'], state['experience'], state['health'], state['mana']) == (96679, 90, 12, 4)


def check_level27_vampire_melee(base):
    save = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-devil627.sav.gz').read_bytes())
    game = api.request(base, '/api/2/games/load', save, 'application/octet-stream')
    route = '/api/2/games/' + game['id']
    for action in (1, 1, 3, 3, 3, 3, 1, 1, 1, 1, 1, 8, 8):
        turn = api.request(base, route + '/move', {'action': action})
    state = turn['state']
    assert turn['message'].splitlines() == [
        'You missed the Vampire!', 'The Vampire touches you!', 'You resist the attack!']
    assert (state['x'], state['y'], state['health'], state['clock']) == (23, 19, 37, 143145)
    assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == '7cb365cf2c00746453877c0aa5721b6bb9dab20fef7619f32bd08d8ce4fce976'
    save = api.request(base, route + '/save', binary_response=True)
    start = int.from_bytes(save[12:14], 'little')
    assert save[start+60:start+64].hex() == 'f4313279'


def check_level27_melee_year(base):
    save = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-east627.sav.gz').read_bytes())
    game = api.request(base, '/api/2/games/load', save, 'application/octet-stream')
    route = '/api/2/games/' + game['id']
    api.request(base, route + '/move', {'action': 8})
    for _ in range(17):
        turn = api.request(base, route + '/move', {'action': 7})
    state = turn['state']
    assert turn['message'].splitlines() == [
        'The Vampire dodges your clumsy blow!', 'The Vampire touches you!', 'You resist the attack!',
        'You feel less protected!'] + ['You feel less resistant to Acid!'] * 3 + ['You feel nimbler!']
    assert (state['health'], state['maximumHealth'], state['mana'], state['clock']) == (32, 32, 25, 144045)
    assert base64.b64decode(state['attributes']) == bytes([60, 60, 60, 50, 42, 44, 40, 31])
    assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == 'd3785ba2cb0c17ed657bd58c2633df5d6e3b0ce8e2e167cb1b845d4967c1a7c1'
    save = api.request(base, route + '/save', binary_response=True)
    start = int.from_bytes(save[12:14], 'little')
    assert save[start+60:start+64].hex() == '135b28d9'


def check_level27_spell_year(base):
    save = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-archer627.sav.gz').read_bytes())
    game = api.request(base, '/api/2/games/load', save, 'application/octet-stream')
    route = '/api/2/games/' + game['id']
    turn = api.request(base, route + '/spells/cast', {'index': 21, 'continueOverdraw': False})
    state = turn['state']
    assert turn['messages'] == ['You feel more resistant to Acid!', 'You feel less protected!'] + [
        'You feel less resistant to Acid!'] * 3 + ['You feel nimbler!'], turn['messages']
    assert (state['health'], state['mana'], state['clock']) == (16, 13, 144045)
    assert base64.b64decode(state['attributes']) == bytes([60, 60, 60, 50, 42, 44, 40, 31])
    assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == 'e5e5035d2528ef2b493cbd09e15a2b8e07fc4a43968041814cd22e5f75b0fe85'
    save = api.request(base, route + '/save', binary_response=True)
    start = int.from_bytes(save[12:14], 'little')
    assert save[start+60:start+64].hex() == '135b28d9'


def check_level27_vampire_pursuit(base):
    save = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-vampire627.sav.gz').read_bytes())
    game = api.request(base, '/api/2/games/load', save, 'application/octet-stream')
    route = '/api/2/games/' + game['id']
    # CASTLE2 moves the Vampire southeast from (23,19) after its target row clears.
    state = api.request(base, route + '/spells/cast', {'index': 21, 'continueOverdraw': False})['state']
    assert (state['x'], state['y'], state['clock']) == (24, 24, 140970)
    assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == '486968cbc70fbe64b814e083d89b33eb3794d6c73b16550f42e4d3485b7877b5'
    save = api.request(base, route + '/save', binary_response=True)
    start = int.from_bytes(save[12:14], 'little')
    assert save[start+60:start+64].hex() == '1d71b558'


def check_level27_unseen_door(base):
    save = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-pursuit627.sav.gz').read_bytes())
    game = api.request(base, '/api/2/games/load', save, 'application/octet-stream')
    route = '/api/2/games/' + game['id']
    api.request(base, route + '/spells/cast', {'index': 16, 'continueOverdraw': False})
    turn = api.request(base, route + '/spells/target', {'x': 33, 'y': 44})
    assert turn['state']['clock'] == 152720
    scene = api.request(base, route + '/scene')
    draws = [op for op in scene['operations'] if (op['x'], op['y']) == (29 * 32, 38 * 32)]
    assert [op['resourceId'] for op in draws] == [36864, 348], draws
    assert draws[-1]["mirrored"]


def check_equipped_traps_and_creeper(base):
    cases = [
        (7, "666667878887777777777777777781111188888811", (27, 32, 15301, 8),
         "You are barely missed by falling rocks!", "78eb5308",
         "ef529c09bb3d197bfd2af6716658039917eb3529e466af431612e4ee0d1e7b3d"),
        (8, "55555555544444", (53, 33, 15901, 6),
         "You are hit by an arrow!", "9e35ccba",
         "ce1b660bddb164ed7f268991624098cbb7e7809f7e4022a93353df948829d273"),
    ]
    for level, actions, expected, message, random_state, map_hash in cases:
        fixture = Path(__file__).with_name("fixtures") / f"fresh-equipped{level}.sav.gz"
        save = gzip.decompress(fixture.read_bytes())
        game = api.request(base, "/api/2/games/load", save, "application/octet-stream")
        route = "/api/2/games/" + game["id"]
        for action in actions:
            result = api.request(base, route + "/move", {"action": int(action)})
        state = result["state"]
        assert (state["x"], state["y"], state["clock"], state["health"]) == expected
        assert result["message"] == message
        assert hashlib.sha256(base64.b64decode(state["map"])).hexdigest() == map_hash
        saved = api.request(base, route + "/save", binary_response=True)
        start = int.from_bytes(saved[12:14], "little")
        assert saved[start+60:start+64].hex() == random_state

        if level == 8:
            for action in "5555677777777":
                result = api.request(base, route + "/move", {"action": int(action)})
            state = result["state"]
            assert (state["x"], state["y"], state["clock"], state["health"]) == (45, 38, 16251, 0)
            assert result["message"] == ("You deal the Carrion Creeper a solid blow!\n"
                                         "The Carrion Creeper attacks you 6 times and hits you 4 times!")
            assert hashlib.sha256(base64.b64decode(state["map"])).hexdigest() == (
                "e9f0b5c06f97161154b93e27ad8953dc8815daf56077fd33224ae84c72fd7d3f")

            game = api.request(base, "/api/2/games/load", saved, "application/octet-stream")
            route = "/api/2/games/" + game["id"]
            api.request(base, route + "/spells/cast", {"index": 0, "continueOverdraw": False})
            for action in "5555677777777777":
                result = api.request(base, route + "/move", {"action": int(action)})
            state = result["state"]
            assert (state["x"], state["y"], state["clock"], state["health"]) == (43, 38, 16401, -1)
            assert result["message"] == ("You slash at air as the Carrion Creeper dances back.\n"
                                         "The Carrion Creeper attacks you 6 times and hits you 3 times!")
            assert hashlib.sha256(base64.b64decode(state["map"])).hexdigest() == (
                "bd1fe0931d32cb23d72e35dbdf34088cbd01397c500d3b405006c5dc94db94db")


def check_equipped_routes(base):
    glyph_route = "9x923344566778111x9345781x" + "5" * 15 + "3" * 17 + "5555577777"
    north_route = "7" * 20 + "655555666556688" + "1" * 37
    southern_room = north_route[:45] + "5" * 12
    cases = [
        ("20", "qq66677773333222q93345677111xqqqqqqq66677776666777777655" + "4" * 18,
         (20, 34, 48788, 11), "d3d6134a",
         "c84709fce3791fda076e49036ff95a23a0d4107b73e9be4b7e3f38fb62d664f9"),
        ("20", "qq66677773333222q933345567771111x666777766667777", (5, 13, 44101, -15), None,
         "74899bd1c0a914fe20bec9d8fe4577afcf99763256b974b53751a1b378c7c1a1"),
        ("20", "qq66677773333222q9x", (46, 53, 43401, 4), "44961b19",
         "95a0be69c9d38cc1eaeab64deedbb219fb734b8a6aaac9893197d054d44216dd"),
        ("20", "qqqqq33333355555qqq33333333", (34, 11, 46851, 6), "10b34180",
         "eb13486578ea9cc493c7bf153457fe6f9e5acb59fbcb4f4d6d872a11032df0cc"),
        ("19", southern_room + "33333337777777" + "1" * 11 + "5" * 11 + "33333333q",
         (25, 58, 40726, 4), "8f3ef958",
         "8f7b04103a9b84c5efc86c408a03fc8a84379987d08b0b98fb940a6ad007bbfa"),
        ("19", southern_room + "3333377777" + "1" * 15 + "5" * 15, (17, 57, 40051, -3), None,
         "f53501bc1e10a5ac28191a56de6d627bd70f266899566848905bd86a9204aa8a"),
        ("19", southern_room + "3" * 8 + "q", (25, 58, 39276, -8), None,
         "25255801d73e6a8a9f9312d766f13b8eb5e9d72c68f31d0aa5dd4c9fbc76a7cf"),
        ("19", "7" * 20 + "655555666554", (21, 56, 38426, 11), "95e385fb",
         "6a5aba19266d1aabe9cb8ab1d8b8be685c4541155b3397334300caf08765bf3b"),
        ("19", north_route, (17, 19, 39401, 11), "690f3612",
         "5532eea5596d93b7a9efa300542674b0efbf5bff46f41c6e49e3f347bafa5f00"),
        ("19", north_route + "33333333", (24, 19, 39626, 11), "4b516a70",
         "d4aee45fa834ca099bf7fb1439fd67cf1c3a085d330eed96ff1d81b091de2d3d"),
        ("8-north", "8888777777777777777777777777777777778686868888778888", (2, 40, 17101, 11), "06c2b14d",
         "8c1ad7f19611ad3b410e8634693d700587aa8fde239709d98c2979034d56bee8"),
        ("8-north", "8888777777777777777777777777777777778888888111111111111111111111111111112", (12, 11, 17601, 11), "c344844e",
         "041f76d3564015d1085dd37540b1f737cf27738058d9749cd4f962c3677631f9"),
        ("9-west", "46678777777777777777777777677788", (21, 45, 18426, 11), "2465d5c4",
         "2f093c6db720c1b96842f940391a92ff1d1a187a823263a8142b8e909b6d0181"),
        ("10", "54445555556555556777777777777777777777644444444333333333334444444464444444", (44, 44, 20376, 11), "15f625b8",
         "b0befdf1a502d82241204a0ddb156eab45627e11a3c1bc5ec854d26d946aad6b"),
        ("10", "54445552333333343345555566666", (42, 20, 19201, 8), "6debea94",
         "5570c7144a3617e50af8f35f3b2de83fc6c0000d9f8669c4170f47c1e775574d"),
        ("11", "222h22233443242223333333334433333333211211", (49, 48, 21526, 10), "48e358cc",
         "ffee0a4728e7374d36d7965e9c8e1a9a08acdc060a6e9ffdc37b20ec9bf4232b"),
        ("12", "4655555555555555555543324443432233333321", (40, 45, 22576, 11), "54b42cce",
         "3322709bdc58e6a33411c0b9271910bc6a2676e4f2de2d0a3a4675b114103a39"),
        ("14", "33333333q3346768777777777777677665555567777777777777777778888888", (1, 6, 24851, 11), "5592955a",
         "a088a3b81186cb7978e0ffb658d54182c8178c871cfce7db4a3664294cad6c42"),
        ("15", "55qq5455555", (8, 55, 26326, 11), "c43bc9b1",
         "7f307527a7e8102e288f416a28a9a3ef1a1b57d8712e479e4590ec879feb54ed"),
        ("15", "11112333333324444qqq", (20, 44, 26851, 11), "4e27d094",
         "ec810efab9251e6573c772770c3bf89bf32f463ae47388d8ba60d35ac0671fc5"),
        ("15", "11112333333324444q432222", (24, 43, 26126, -5), None,
         "868c5a15588f6289bca7b40c104b8c06434cb5af6534b497e2e5d173a1f200e2"),
        ("15", "11118113323333333333333333333322222223211232", (40, 27, 26026, -4), None,
         "a5494d7cb4babfb434ce50cce1205bff2a0527d48742744d84d88f294be61ee7"),
        ("15", "111181133233333333333333333333222222232h112322222333333223211", (55, 17, 26451, 11), "32f82736",
         "aa96f3f92d851a04f79ba01223d519e37f8617f5a7eb4f6cdb7a69429cfa487e"),
        ("16", "1111877778787777777776677", (40, 9, 26976, 5), "27eaca99",
         "fb7e4c4a48e302052ad98469c387074d775f9b9be177bca7d78d2b7598856434"),
        ("16", "11118777787877777777788", (43, 6, 26951, 2), "3c7c885f",
         "c9d3d143c1cda3d07042af82aa4bbc247bee2741fbc4b1182d82562d006b1ce2"),
        ("16", "15151111877778787777777777778887", (37, 4, 27151, -1), None,
         "a160ee327dd18e24532df66e69a22cfbb65d5ec56673b917546d5424c56577e9"),
        ("16-north", "118888188", (15, 27, 26726, 11), "58727966",
         "20aada75bc8f785196b8664edc82821a48421483fd1b36875a6b9f0bef921c77"),
        ("17", "543333322", (24, 38, 26976, 11), "129c7ced",
         "34e37f56ed198278e0e8bc8da40359a8d45920827f09deaea1502bccd05f8f62"),
        ("18", "222223343333333333333", (22, 55, 27551, -8), None,
         "e43c2f4f06a9bcdb26f9da7229f5ffd35d677f9feb356428d7fb83c0066a1a64"),
        ("17", "11111111111111222222322234443333443211", (38, 17, 27726, 11), "b8aaf1c1",
         "6eb8ed065f1acd03017d3badcfd7681f36e40906ff8d087623de5e8cbeb828ac"),
        ("18-north", "55555", (37, 24, 27951, 3), "c928eb5f",
         "e3114e9c5355c2a2677aaed59fc7774e941cff098eaabeaca95b750242434540"),
        ("18-north", "11111", (37, 21, 27976, -6), None,
         "2aed936745d4a909f064499905d557e8477b81038d20e31071819ede09cf5d5d"),
        ("18-north", "9", (38, 17, 27776, 11), "c5553175",
         "b20ab9e91c54d5db1d41b7454c37e4ca031440f656d291a95e959dc692f0c89f"),
        ("18-north", glyph_route,
         (49, 42, 29501, 11), "a0c6ef7f",
         "ebbbb6c26e56b5c56186b9b706d8410b736c0af1a88e4fdfcca5a1f453493063"),
        ("18-north", glyph_route + "7" * 20 + "6666q", (25, 46, 30701, 11), "236bc899",
         "4e8b56e83b5e798e6ac6d0d42fb558c8ff131aa2e2f604b1a358de8473b65a68"),
        ("18-north", glyph_route + "7" * 18 + "5" * 7, (31, 48, 30151, -1), None,
         "32c7bf2709a7391d0c9a47c3e85d7e76f5abacf5eff2f350fef0f87acf32cba2"),
        ("18-north", "9x923344566778111x111", (37, 19, 28301, 11), "511e0b97",
         "366c32a11bd4694a4eca440a0ee0a6a596b2118fb26a541b47b75fbb39a91932"),
        ("18-north", "9x93333333", (45, 17, 28001, 11), "5abe855e",
         "cddebe416159fae8bb731144114cce624754c235027674267da66ef2a83c57fe"),
        ("18-north", "9x9x", (38, 17, 27876, 11), "38061a10",
         "e9d37a77b05e320a7b6bd9c5bee1817810def92cad9382fed2ff18fdf18851d3"),
        ("18", "9", (5, 59, 27051, -6), None,
         "05c03faaec44c9f42f502d7017675a766b43c53d526260fb3e5f4c0a6181e000"),
        ("27", "11111111221188776655373737445555555", (4, 34, 82168, 5), "4fb727ca",
         "1e2bf4115ad3bb9e47e1b35df58120931c1a6424c8a6c2c6af386fa22826421a"),
        ("27", "11111111221q43333", (10, 27, 82393, -2), None,
         "217addccc07ad993a342e2e6b9e199e9ad13c71b87d56886041e5dfd8f7e8440"),
        ("27", "1115", (4, 35, 81443, 0), None,
         "91da5650f75b32dcaa039b031f421595b9a9229abecdabb7752dc30249e6fa7d"),
        ("27", "999", (4, 37, 81493, -4), None,
         "157deb4ced2c94b0fb1fd051247e8e843213733d3c7bdbd734d85fae7a65ca06"),
        ("27", "5" * 7, (4, 44, 81543, 4), "5271e12f",
         "791076ac2ebd895ffbc9ca3f1744b70d900f0f04001a85747ecdcd95324ed4b3"),
        ("27", "99", (4, 37, 81443, 1), "a909bfc8",
         "92e4e64a4453fa665d3ad89222a46e6a96564d1aac8a87297e7269bb80931b2e"),
        ("27", "1" * 8, (4, 29, 81543, 4), "b97b17a8",
         "98e399c1aa4116fd8b87894068fff0bcaf56b119d9f23ed709021313f873f2f2"),
        ("26", "9x" * 6 + "22233331111118888777766777", (45, 51, 81318, 6), "9526cf9b",
         "74501d3194ba3f1eed369cec00f21a51eb76331130709172c60b9ecb63de64e7"),
        ("26", "22233331111118888777766777", (46, 51, 81043, -3), None,
         "481b3ead024a7b430668179e449093d395f2fa0d726e23e299bf666621edae51"),
        ("26", "22232877", (53, 57, 80543, 0), None,
         "8f17939c7a18679ed356e467d82655ee5b0e2d126fd3a77e5cf3fef92215c6e7"),
        ("26", "222333311111188777", (55, 51, 80868, -4), None,
         "aeb33601caf48f62b1ca734e0f1134d7688e9f4baecb76c3057d2e54d42248f7"),
        ("25", "222223344433323444432111112333333qq332222111111133333333334", (50, 43, 80318, 11), "0f33f37c",
         "c67ca6f16fff949310599a7ec4b43f405d39a1a6a55582475f24f7117cc58fec"),
        ("24", "11888233333332232111111112221877777778", (48, 7, 77643, 9), "eb76e6be",
         "38248ddd64d62e9f083dc5413ae4d14904f584f4af97ebba6939efc3b0dc33f5"),
        ("24", "5" * 11, (45, 40, 76993, 0), None,
         "ef150b1bc90ee8653d10839bafe0ab1098d4c7294cf684ee2fac310b6e18842b"),
        ("23", "4445555556665q77777776666", (43, 45, 72568, -4), None,
         "ce9e2dfb661a268893945a03655849f39f0123d8f7853b783204bac15350e871"),
        ("23", "4445555556665" + "q" * 7 + "7777777666667867766666766778766", (23, 54, 76668, 9), "cc7f1042",
         "d0a7da9db9afdbb076ff1fd46ed6a0712bc92822e5bd5e9df3905269e6663358"),
        ("23", "4445555556665q7777777", (47, 41, 72468, 9), "4fd575e1",
         "94a3132cae57737144bd829983df029ad404e98ed232c4611cecf4df00e039a7"),
        ("22-west", "433332" + "37" * 6 + "3" * 18 + "4" + "5" * 17 + "433324" + "3" * 14 + "22qq33222",
         (56, 36, 71318, 9), "043481c5",
         "abf0b2fcf27c9ed345faaa2517559d0fe5e8af61175275d7375ff443b07bedd0"),
        ("22-west", "433332" + "37" * 5 + "3" * 18 + "4" + "5" * 17 + "433324",
         (35, 41, 69518, 0), None,
         "81b24443295ce3cf37fce5695c055ab589c739d06c372b77f5cc7c7334952209"),
        ("22-west", "433332" + "3" * 18, (28, 22, 68668, -8), None,
         "2c5fa0dd06befcea38bed66254a975fe7dd91b6c3a992d10651f5cab40b0879d"),
        ("22-return", "r7ppprprp7p9", (28, 23, 84443, 13), "a8f280e0",
         "12fb51d3df89f165655e69f7177ec74abb12c530926ad5533ed6aae6d083fe0a"),
        ("22-return", "r7pppp", (33, 27, 84193, 13), "0e2bc38d",
         "a9ece874457a4f9116c1beac35aa799036c354d63983691874cd170c0324c74a"),
        ("22", "944" + "3" * 12 + "4333222626262x", (4, 22, 68068, 9), "beb7cd3f",
         "fc7fe7d6a6850741f94cdac2d27e18e0fb01fe4d5ebc4493047ec6a23c9d301f"),
        ("22", "3", (16, 7, 67393, -9), None,
         "f03292df13a5909030d9d70c9d165318b48637b585284c59565d86bd7ca32f6b"),
        ("22", "44443", (21, 11, 67468, -15), None,
         "448014b59ac849b91b2a044c3c17d5e35edaabb21b593cf77256990bfc176c3b"),
        ("21", "h33355455333" + "q" * 18 + "7777777665555665555" + "3" * 10 + "21",
         (28, 23, 67318, 9), "c5911786",
         "f6631ca3f26494b31ac3d3a7ca6614bc06353b8bb90e4ec32fed5cf49dcd61ed"),
        ("19-return", "p45pp", (13, 4, 85193, 5), "d4f35332",
         "8bf126c750531c7a27ffddfd40165cfc5fce6c868ccc3fd0271fa32cefc9e5e8"),
        ("19-return", "p546h66663r4pp", (15, 12, 85493, 6), "ffd26353",
         "41ef0744c8748a152143b29dd2c954b9241ab0c02c722f28182c1bdb802da7f6"),
        ("19-return", "p5ph5rrrprr3prpp7p3r534ph455h5hphrprrrhhphp9", (11, 6, 86896, -8), None,
         "5bc40f545f67cd5fc9b77897f1743fca671d40b7148b1e7a88c19efd3642c562"),
        ("19-return", "p5ph5rrrprr3prpp7p3r534ph455h5hp7rr73rp9", (11, 6, 86618, 13), "fa9ba59f",
         "f66e383e28dd90201d59d9b08a4b6458475197bbd64a1082798c2bed6089d563"),
        ("14-return", "rpp4rpprp595", (33, 27, 88443, 13), "5fa74934",
         "2a6a45d52f9101abdcdfcaacd1035e9360bc99179688ebf96eebac6d36e74bfa"),
        ("14-return", "rpp4rppp119", (33, 26, 88393, 13), "6abfd69b",
         "e7864f98849aaf186e33d99040480c4f81897c27db1cdbab43a800bcc4121ba6"),
        ("14-return", "rpp4rpprp59", (33, 26, 88418, 13), "29e57354",
         "9a590ba35c094dc88b3f61e29a914ce78f35ca11fe682d1180e1bb8c8af0e6b9"),
        ("8-return", "333rp19", (14, 53, 90868, 2), "01b46000",
         "ee34c95c8d345ba232dae22bd0e9155e73c2b923d6e56fdf40aec968b586e71b"),
        ("7-return", "rpphrphrhp1889r", (31, 30, 91518, 12), "9a326546",
         "c02b3227da135bf68141ee5905d652078815c30b3efc414c99711d4a0bc9d30e"),
        ("6-return", "rrphrp6667889", (27, 43, 91943, 11), "2610e949",
         "e0b7326914f9c2a4d48a271ccc647114c49f8b36327676f5950cdd13749add64"),
        ("6-return", "rrphrp66678h", (7, 50, 91943, 13), "bdafbb61",
         "835972dd32dceda60a8a97d869a94ac7bc53fb0ac83dce9bbce0267647f20001"),
        ("21-wolf", "rph45p3p8rp7", (29, 23, 151245, 19), "266ea78c",
         "34bb5ea0203c3810fb650a2b9aad6211a1d47c91e16f7cd1dd90a1289b05feb3"),
        ("21-wolf", "rph56p3r33ppx", (16, 7, 151253, 20), "e435a7b8",
         "047a9c528105b447dab8f7d32a0c5b9048a263080adbfc5bd04391428f8703e4"),
        ("24-devil", "ph4prp122r2x", (26, 1, 152751, 27), "d21b0276",
         "4ad760dd08fa4f827ae5ee06227b385256606144c68162ab40bbc90ad4dba806"),
        ("27-return", "rrrrrrrppppp3", (5, 23, 153933, 34), "b6b6bc5f",
         "3d9a0adb7eb4c466852ddbec267b6b8923e2a1af95619c153158137f05a2b3dd"),
        ("27-dragon", "ccccp", (16, 36, 154341, 30), "886b00de",
         "e388804fb869e60f3c19543ccf2a555f0e3a0836c03494b1d0c451c85addaa6c"),
        ("27-wizard-teleport", "hhrrhrrrrrr", (22, 27, 155799, 20), "f0e7c319",
         "3bc1541d8866edcf579a26363ba8b947ca1b26531594a26d7aeed9f879350c24"),
        ("27-dragon", "cc3", (15, 27, 154241, 4), "66cdcfa4",
         "90d054e531a559d94a9c4440ddc04f0c75821e7b422fb61f7b353f36dec87ad4"),
        ("27-return", "rrrrr", (4, 37, 153554, 34), "18eccf5d",
         "8b96e02915c76fda09484cfb78697c2f9defd87d0996f1dae96e5317235c61dc"),
        ("24-devil", "phhrrr", (10, 45, 152577, 34), "2c5136a6",
         "56ab1651838feab4d7580fe88a46bf55c20a47393b789e2a228e118aa7475165"),
        ("21-wolf", "rrr", (21, 8, 150879, 14), "faa89f8e",
         "7c81e4b5dbab34f2c5fba0f9a5e7d761660feb899257dc8b7bf42554694fd29b"),
        ("18-east", "rpp7rprrp66666x", (45, 45, 150255, 34), "b94aaa36",
         "49a46dc46d9213fe552a4244b55bb276a006422a7f33c12bb5c1a84cc5a097f8"),
        ("18-east", "p4rpccc7", (33, 35, 150031, 11), "954cca04",
         "f552771a130d87faa03379660371614714abce92353be1680c085538049a5b8a"),
        ("18-east", "p4rp7", (33, 35, 149881, 28), "9637a07e",
         "7056ca7474fa2836314c249fa5fc26286ae6e7c2984ee3fa2338338dcf20fb75"),
        ("18-east", "rp6pprp6", (34, 51, 150010, 34), "cbfe8fa9",
         "5032802418c5af4813af05cce474c5e94985a75c912f36007ae22d54673eeb68"),
        ("17-giant", "rrprrrrrrppc88h8cccchhhhh", (29, 18, 149307, 34), "64f51452",
         "3fb1dbb2264505d06856158eebfad252e599d8094af2178b1b49b56e5090cb70"),
        ("17-giant", "ppp46", (29, 14, 148286, 24), "48d87a01",
         "ca5e1975357ab03cbd2e9cdaf78db0d5947688ad9b5852b9c311c4859e39faf7"),
        ("16-lizard", "777", (29, 29, 147470, 18), "3ae25256",
         "7fae43b253973d78dd584c46ac13bcecf56de28679f016b17a3fa199c779174b"),
        ("15-bear", "pp3", (2, 35, 147083, 24), "65b156ca",
         "405531ece164c2ae943ede5145a7c2e7e736395b07cf4a9f1fe7e72dce9dedb6"),
        ("14-magma", "p55rp77", (27, 18, 145363, 17), "c6863791",
         "214133ec11b0b562a6dd4b2b2e1b164ad6ffe781744efe00874aba7c2097e472"),
        ("13-slime", "3333", (37, 10, 144847, 34), "e9cac1d6",
         "71000c8bf82a0fa3319984e5c940f37b640bb38ca39cd1a0e60429d93c252f55"),
        ("12-north", "php3", (3, 33, 144131, 26), "08f1b661",
         "8349b6db1fc34e884303e830369748b007c21c4b54788139b8b818c078e43cee"),
        ("12-north", "rrrrp3p5ppp", (26, 49, 144439, 34), "394ddb1b",
         "d4906fe97b1de4e9f34ccfcbce5f8da68ed6c525b163d6f105da781e0abfc410"),
        ("12-north", "rrpp5p5ppr5p", (11, 54, 144468, 16), "d2acf811",
         "aca1677c029d5e369ddc2134d01c8d1eaf37a30f171ac095b971c446ca68ca28"),
        ("11-white", "prrp6", (34, 2, 143657, 32), "915988b3",
         "04422ede14d674d92a83c0a8c322940c243fd6570b0846b01f581920c3e4197f"),
        ("11-ogre", "4r555", (49, 8, 143086, 29), "7d7e0b5c",
         "e57b8bc3dcf6f65dc0196c073ef28624737261f8a037a26beb8e925ef903d4f4"),
        ("10-statue", "cc4444", (34, 4, 142670, 12), "cd8785fa",
         "35930d89cc344ae6da62ecb70102556c8683a1586ef040901532375cc5d44b3d"),
        ("8-east", "88887prrp7pp6pp", (11, 32, 142109, 34), "02ab03d5",
         "8ed4de09f8a953ee4db1c6c6fbbc46e132d6ecfe4c79ea475fe3f6c43522d9de"),
        ("8-east", "pp7", (58, 47, 141656, 26), "a22ed948",
         "a799d34501cd8ac272b72afe8b0563c44d79909117c29d36e20b9f84badac3f2"),
        ("8-east", "rp8", (59, 52, 141635, 34), "2d020e47",
         "c9a8e02e5480f56fd6587cb97abaff1e2f0869c75f8f0348bcf53c863654b851"),
        ("7-stair", "2ppx", (54, 52, 141506, 34), "e1ea2d50",
         "aff2b570eb8308362776fe32cf0e476903e701774c445ade6eda2ff39ca4ebb0"),
        ("6-detect", "d", (33, 25, 141140, 34), "b24927cc",
         "1638ecbf606fab1bb787d53d6c16b6b83dd902690f6abc3256f032312495b5ea"),
        ("6-berserker", "c2", (37, 21, 140174, 13), "0fcaaa83",
         "02962c786f26662581044b8af84a18c412f8b750e4eb937b0c351f40c9f73e2a"),
        ("6-white", "p77r77", (35, 32, 139524, 5), "5134bef7",
         "e4d21b4572b0dc5fc7acbf495a91a9d358421928775af7fa26b6e4e306b4a4c8"),
        ("6-ogres", "hhhc5hchhhc5", (42, 31, 138837, 12), "1dcf06aa",
         "27a33b8aafe524f0069808aaa9f872504ff56b0d3bd4bc52658f4e177743e0d0"),
        ("6-ogres", "555", (42, 31, 138387, 3), "99e99fbc",
         "a03ab7ba34a570a3e5aafb1d35e5b8b7bc914cc92cf0923173a0e1d63842e784"),
        ("6-corpse", "pp444hhrrrrrpp", (42, 31, 138137, 26), "41496d44",
         "1f3f13c627d910ae69cb2707b3671114bfe88fd7f24c4a1eb369b0752e5ff313"),
        ("6-corpse", "pp444", (25, 37, 137687, 18), "62eeb965",
         "ac495882a8703a4719978cefac07c4e92597b67d00beb3fd491f8acdf7e2f092"),
        ("7-gray", "5p34ccc", (59, 44, 135771, 17), "288d7a6c",
         "3d57859efc10ec2d660c0889460b188de693d92dcbd98f6fd83e8c606dcad944"),
        ("7-blue", "43333pp4prprprprrrrrr111ccc", (57, 35, 135113, 6), "3587cd60",
         "7c8e976d7dabea3f3b626670e8c57a85bbf66cf386759e95299871cec6813ae9"),
        ("7-blue", "43333pp4prprprprrrrrr11111", (57, 35, 135063, 4), "72f6a77b",
         "85dc6ee8bfa014f6ec10a946b29205d80688674c4f6f23f60ae1f29b751ba8fb"),
        ("8-thief", "pph11", (24, 11, 133528, 26), "602f1aa5",
         "bc1aa98329bac4e86d5c00653bf2edd746cec280864ffb70e3a19e29617576ed"),
        ("8-thief", "php2r", (23, 6, 133507, 26), "e1cfbfb9",
         "e1e7fbe29dadf4f99d395c0b851d30562e69157f63ad17a5a1fc44c54361421f"),
        ("9-corpse", "55555p778h8", (16, 8, 132499, 21), "7bc9b76d",
         "a0da683d22fc08081604ae1171d3dac3f5b367e640983f60a699ed06f1d51957"),
        ("9-corpse", "55555", (29, 6, 132262, 23), "eec518a3",
         "38941a36ef86b4acf90703f03f8358f88c2efb1862aad6386e9033abe3663985"),
        ("10-ogre", "hrhrrrrr77777ccc", (47, 50, 131738, 16), "673e33eb",
         "40de570456bccf6b812ea382cc247005a5fbf10f21725f221ac516f9b70eacea"),
        ("10-thief", "rrp7hr4prprrp777ccc", (51, 50, 131022, 18), "f0811ffa",
         "5e811b597ba91a8997761f1bda04242176afc64157161c9af54ba68d102cb476"),
        ("10-thief", "rrp7hr4prprrp777", (51, 50, 130872, 24), "34f55c13",
         "8cfcf22808a6ae8490f6198039019ccff0185ebf48bee4b9411d5522899149fd"),
        ("10-thief", "rrp7hr", (31, 29, 130435, 26), "74baf976",
         "5a158c70ea84d89e702fb56e4a281128173e0a36feb2edd2929d124f6c308ce2"),
        ("11-rat", "55p188888888c8c1121", (43, 36, 129361, 5), "fd7e5df0",
         "8cbe3d98bfdb2b2ce9aae1feefff7c75d9ea84ab39ebdc34740106c1052ea44a"),
        ("11-rat", "55p18888888", (42, 39, 129024, 23), "ccfa0fa4",
         "906a0b46c124ee059e96fb6a3d294b1910ed51a806d63d16cf220ad8c88be97e"),
        ("13-viper", "55", (33, 26, 127598, 26), "e9d66c18",
         "367aded97fbe1a0b281a4b5d1a7ecb7202cc14afca757c2eb85964797ca694ac"),
        ("14-ascent", "rpppp", (15, 33, 126906, 26), "9a831085",
         "f1a296fe57adfd3418c9709fc1094aa12fbcf3fd8f4f6d3f24957581e7edd5fa"),
        ("14-ascent", "rrp4p23r", (10, 18, 126990, 26), "a1fcc0ff",
         "e20536460e656fca38c4e0533b5869c0c14189e1d84921aa15d989a514f75732"),
        ("16-pursuit", "pp67prp", (38, 27, 126226, 26), "43b5b014",
         "0a145b56ac46f0e7f75820376d79c44a7feb4680bc81b2257cbf95c810c56f06"),
        ("17-clock", "hrphr678r689p", (52, 8, 125970, 26), "c9c75fa8",
         "859750deeb9c024ad63d5ec8706d9fb52e2361f9c53e3b3062b4c877c0320086"),
        ("17-clock", "hrphr678r6", (25, 11, 125864, 26), "e09a01c0",
         "bf539dc7c1a3b87f328b37d57254a237ba382a75fe65b8b7156c659f9fff417a"),
        ("19-wall", "ph666p8r89pp4rpprprp9", (38, 17, 125452, 16), "ed30e8b5",
         "a9cc60436ab7a085ee36d07ff361fdb1e3c99e7402f73ede761645950ed92d87"),
        ("19-wall", "prh66", (14, 11, 124772, 9), "69b889db",
         "919ecf5a5cfee283d387540706313b5f21beb23080a1b62b64ce397472c9f658"),
        ("20-ascent", "hp224429", (10, 4, 124353, -5), None,
         "0e1f36ea77e0d9250c9e3e13cee6cdf7cba99523c62f996247a6c0312e7988b1"),
        ("22-sight", "3p6pp11rrp77rprp67789p", (19, 18, 123708, 30), "c122a97c",
         "1df8299dcc456dcf9bb02daf76cd2c5757a00f8c262265babe851614cd92d89c"),
        ("22-sight", "3p6pp11rrp77rpr", (22, 13, 123363, 30), "f46d7a09",
         "8a55795dd7cfa60886a0f84172e354997be47ed3ecfaad9c2ea4a4da87912db6"),
        ("23-red", "r", (23, 54, 122243, 30), "f3b66610",
         "9de4da686f367e751a512fea38e259a25d84c285670c8176e2bdb95be4d0ff2a"),
        ("26-sight", "2pp", (8, 25, 120643, 30), "7b8aa41d",
         "986db38e044ca5b45e913ef04ddf3f2fe169148954fe17e23a7b4a9f012dfc93"),
        ("27-frost", "456rppp666pp", (31, 54, 120716, -11), None,
         "b03df5190f3c079a296c0a2d540e104ac692e5ed49975a0b76ea06d88a0c1483"),
        ("27-frost", "456rpp4pp", (31, 33, 120567, 30), "0df3aec6",
         "f196007a50a500701ec052fe6cf0bdab502ed1d8a654b9bcca9ae1bb9d4b518b"),
        ("27-frost", "4rpprp44p6", (30, 42, 120642, 30), "280472e5",
         "8195887eebd21c8501e6a5de27f5ebca57cbd719e498c14439dbf66028b43b5c"),
        ("27-frost", "456rpppp", (31, 40, 120530, 18), "c8d4ce47",
         "fa6a1a7effc0332aca723a8544cb65da4b8eee4a55d9c9c7109152dc83396a25"),
        ("27-ancient", "pppccc", (14, 15, 119894, -34), None,
         "5c4d022d3096a9e81c119d7f1bdd48319a6841b7db26546853363806486e2556"),
        ("27-wizard-phase", "rrr33333", (29, 27, 119144, 12), "60eb4ce7",
         "27fcef8bd65a67c77bab80924a1a5d37c560c4958b2da0b4793a3fe764a6fdc5"),
        ("27-green", "hhrpppc", (23, 23, 118569, 10), "7caf00d8",
         "034ee52e476a70b192a6671e1ded1c7ce125da8b4b6cd5afcd7a5451e02cb7bb"),
        ("27-blue", "mrmm6", (39, 11, 118169, 2), "ee8e6488",
         "0c2ebf40f1f8071aa0e1bc542f4a0ccd4886457180a8857801243b1d4a1239ee"),
        ("27-blue", "m", (39, 11, 117969, 20), "5d0c8515",
         "5dc92389e4ca9f19f783cdb41f04bbc22759b7a49da8be97c3ee8da8d8ee1b75"),
        ("27-lightning", "p", (34, 18, 117194, -10), None,
         "849d8e15395ec010460fe0a460773aa60d79e04d9056cf81c437a4da303ac019"),
        ("27-bronze", "r122", (35, 15, 116594, 10), "4f883bee",
         "fa056f0a9f801813aa0edf487b4c3d40348966de1cab245cff469cc5b069bd92"),
        ("26-helm-pursuit", "hrpphp5454hpprh443hrrp7", (50, 47, 168554, 40), "ac2a7b1e",
         "552ef6049f0b1495a56a17b9dac444a1bed086fc3948fa4779cbe45b5a5f0715"),
        ("2-helm", "53335555555555333333553333333333333333555555555555555553333333555555355555353333333355555555555555555444443345555555", (28, 23, 184522, 40), "8f40316b",
         "78a7bcf9e3e2ab0845d0b69f7838f27f7b5a97a0e22353ee0645f2a800ba76aa"),
        ("3-helm", "rrrrp6rprpp43hp89", (9, 14, 180926, 40), "8f40316b",
         "b5fa47d8dd955a57419bebea838955cceff4d57fa7ca8d97d4920436eaf835fb"),
        ("10-helm", "2p11p11r19", (21, 45, 177319, 35), "038ba4db",
         "53e8f208aeb03e00f623a9539cb176d418d1642d08c5703b70be7093344cc8e6"),
        ("12-helm", "7pprrppp", (23, 47, 175994, 40), "b30aedf0",
         "fc0bd260fc8ea65cdc99907b99cf5c5c334e77787a8793cdaa40a0b0441b301c"),
        ("13-helm", "rrp9", (57, 34, 175613, 40), "3b2d7c91",
         "450e6fb0f7160bc92068c3ee2af3929cfb9dcd6676554ffb44a2f2c7e7bd3825"),
        ("16-helm", "phhrp667rrp6", (37, 28, 174059, 40), "dab8805c",
         "5cb3a54dd86d2a7da47df1b06c84988c37a60313af490e2c187350a4e6f15bef"),
        ("19-helm", "pp49", (11, 6, 170784, 40), "b5c54b90",
         "ea660234168b438f6cb51c42dc83512d084ec67bae3f35e91e101846e7e87954"),
        ("26-helm-pursuit", "p", (8, 23, 167606, 27), "ebbf394e",
         "5cc44f9b62628bd70647b1dd358b8801565e00b8ed548ef3641013e49fde0be9"),
        ("26-helm-return", "h", (6, 23, 167256, -1), None,
         "157ff5563f5a614b3c3f33ab1e1ccff3007f1a6da8f3a1e4a358a055a1f8031e"),
        ("26-helm-return", "phrhrhr", (7, 29, 167556, 37), "74dd7f67",
         "02d2ad4194e53285c1204a50997a006149817bab32f465018499b5c77b3b215b"),
        ("26-helm-return", "p", (7, 29, 167256, 23), "16b885e1",
         "d2d316916ab5c2c88ca8c620c7c7a14b2a66701cd5b889e6a54609f13104fcfe"),
        ("27-ice-return", "77pmpm", (35, 41, 162589, 4), "4945e403",
         "1603444c5b013933243de53262ba910a56cfd2a81b0224c330d60df6fbaae0bd"),
        ("27-gate-restart", "rrrprprprrrrrrrmrrmhppm2mphhmmmmm77", (24, 36, 162389, 37), "f02bcca4",
         "762265be333dd0931c513d547babfa62d5221b4a08f9d7e7594848404a1bd7d6"),
        ("27-lightning-gates", "pprrrpmmhmhm", (31, 32, 158802, 9), "ee3a182e",
         "9dd4c7166e13be728ea8de8d58608172081d1aff5b902b2c141ca6457819a358"),
        ("27-wizard", "7", (25, 27, 115831, -8), None,
         "3a0275118a86300a464d5b06e206322d1645986bd0163e71af14524adcad580b"),
        ("27-shield", "3", (8, 1, 115469, -9), None,
         "fe5167cd72f81d98c1120c582c02a309be2d205c9fb737972f3ebea9c6751483"),
        ("27-shield", "p2p", (15, 14, 115544, 21), "dafbcd08",
         "b7c0dd9927fbbff5032583c7714c37aedd8139383becdfd8e0125103c86a34ad"),
        ("26-escape", "ppp68tt", (52, 60, 113144, 13), "ce15db19",
         "8c07c8b4a708ebbd9aa45baca9519ccc83c294a7d817d9c61db144c28bb98a08"),
        ("26-escape", "rpp", (49, 55, 111894, 13), "bcd4fd0b",
         "52698071337483264177a0a3059fcfbeacf81d1f511ebb0dafedd5f2f48ecfc1"),
        ("27-escape", "p22phh7777rrrrp9", (45, 51, 111744, 13), "8a57460e",
         "5a7dc47a3b89a46683bb953693ddb5fd79e79f0de74d6dda43299e9733fb8f40"),
        ("27-escape", "rpp", (22, 44, 111269, 13), "c0d84757",
         "f73cbfe4719699c25f03e0b0cb2ae6f047622c0767fca1070d29d5744083c7ec"),
        ("27-gates", "8", (33, 46, 111119, -4), None,
         "55579774258687e6d72c956e0a578511b7d29807094a1079dc3116743249aad6"),
        ("24-second", "prpp8x", (26, 1, 109894, 12), "fac5bcb8",
         "21b6ad12f108a67519b78440148974ecb02d567cff97a8bf0b9634df05823203"),
        ("24-second", "h", (45, 30, 109694, 13), "ec0218bf",
         "519e63495ccbd37f06c057e3c9bffb4c9ca37a1391ad202d084da04abb068186"),
        ("22-second", "pp3prp55pp7x", (3, 49, 109219, 13), "5903ccdb",
         "6cc73c3b749db6cd80251c4b3c3ec6758ced47ee5fd6a9868c29e4b461312108"),
        ("22-second", "pp444p4r", (39, 23, 109019, 13), "3113c580",
         "01d596815d68a76a35eb4aa256ee1bc8f8818d1265794daa3b8d7c8e30740fa0"),
        ("22-second", "pp", (31, 18, 108844, 13), "d9c3912b",
         "caabfefb8f3ba42f5da2e6581f3d3ceb774a02f8ed30a98d58bd815612852ee4"),
        ("19-west", "77pp7668x", (20, 6, 107993, 13), "9984dc03",
         "3b5e76ada059824645ef2fb4245b486f3deddc095f60f08d66fe59fef904d38f"),
        ("19-west", "r", (45, 45, 107768, -1), None,
         "832f31746c3bde688ceece7873ed4956d21fa730d877710403ce869f873f71ef"),
        ("19-west", "pppp", (47, 29, 107918, 13), "958e3778",
         "7332be2ffd0701553fcefe9965e734ad98343a8c57579db717da8e88c766e432"),
        ("19-west", "p", (50, 37, 107768, 13), "f29964cc",
         "854f3c6e55cd8dd88b138e9905187c6d7fe70018e4c5ee08876f0d6d2f8d579c"),
        ("18-west", "pp78ppp4p4x", (45, 45, 107718, 13), "aef2267d",
         "28d4e3a754dff11f9e13850ac357bd937631b6c5bdf16579c0109ff147af4ad7"),
        ("17-west", "pp", (12, 46, 107143, 13), "b144aa3f",
         "c54c70c3676a0681606770f6aedf8f3a0ef3c302d1bcd1b7804c3eee6826d57f"),
        ("13-west", "3x", (37, 2, 104643, 5), "a2f1ad36",
         "3e1f1030d81593bd214cfb020224c357a0c405bdecb401fe8fc7e42e039e7834"),
        ("12-west", "rpp3p3prp5rx", (36, 10, 104593, 5), "49bcbf1c",
         "316027c8957ab9591cb76b65a7428c11d840e79fee949b2b7ff844e905c8a0d5"),
        ("12-west", "rpp3p3prp5x", (36, 10, 104543, -2), None,
         "9487ebb87364322009e3b137a1493c4e7055853b70bd8570497a5ec0bf1e6f34"),
        ("10-west", "545", (33, 4, 103493, -1), None,
         "fa1708a241d31002d53d0f28112415cb5eab3a898bad0923dcd524dfd833af84"),
        ("10-west", "prprpx", (48, 7, 103668, 13), "0aa76807",
         "2c8e66e4ebe3d28e988d5a96bca7f7260c666b72a64bb99058db188b62faa3eb"),
        ("6-south", "rpp3367xh", (62, 45, 102493, 13), "ca74a5c5",
         "eea76ef446e7694e28b25d70187d4fdfe84025af57a0610f176e9023a954d16e"),
        ("7-wolf", "66ph6p7pppp4p8", (9, 21, 103018, 13), "82796677",
         "2b924be10f633dd5f51951f32433d66998bea83faa63e8481ef3b7e275cf2f1a"),
        ("7-wolf", "hphp67r", (48, 39, 102768, 13), "b56bd637",
         "cdb365c6dead2ca762548d4c25572260db0761ce3bc821602d6a83e70460a109"),
        ("7-wolf", "66ph6p7pppp88888x", (54, 52, 103043, 13), "630e734e",
         "318b48fd6ae280b91bb7cde8818bf678cfc27eb67cb5d499167879d162abc8cc"),
        ("7-wolf", "66ph6p7pppppp56x", (54, 52, 103068, 13), "d3a6d820",
         "b0aa2b9f163c2a1cff3ac2c160e8d0bc97ab96a3e3731bad038c3976a0616242"),
        ("7-wolf", "h", (62, 45, 102493, 9), "3612d879",
         "92944ccb865c9f52eabb8b9c59a4efa75ddda9881643845344b3024117fc46f3"),
        ("7-wolf", "h688", (60, 45, 102593, -4), None,
         "a41a19e187380fc558204f7405eddb05e63639e555ed2866f0f3b5c04d109af7"),
        ("7-wolf", "php6p", (49, 41, 102668, 13), "cd5842cc",
         "60414f6aeaf9c5d92dd17196ce20b3df266688025ceeac60d8577ae254395b27"),
        ("7-wolf", "php6p7", (49, 41, 102718, 13), "e048fd41",
         "1a05007aff621c6e5362337ff165c51a1375484be67902d2eee7eff5347f4fee"),
        ("6-south", "234", (8, 48, 102268, 9), "d63b0a46",
         "ced38bf719041777f9f993c7ad88d5bcadabe1675d32cebe61aecf615f516221"),
        ("6-south", "rpp3367x", (62, 45, 102443, 10), "1e90d4fa",
         "53c9b65e9c34c54a85a6f03f677e5416322972970a479e5a888f00894f282306"),
        ("6-south", "p", (10, 54, 102218, 13), "c8ae553d",
         "b873cd3893f6f10daa76f390f3a3628c759d32b2854a0edefcd95f47efc2251a"),
        ("6-south", "21111p1112", (9, 36, 102468, 6), "d0994d7a",
         "53e6bf0e0655a52a8e6cc6526f81d56a2538bd6264c709bc680e1832a263c3dc"),
        ("6-south", "21113p1112r", (10, 36, 102493, 9), "c4fb0b13",
         "03554046d5e44e238387ba85fedc541ce1ed0079808796254b14ffa1eaa8ad1e"),
        ("5-lizard", "rrprrrp77p", (32, 5, 101468, 13), "161f1eba",
         "30835cbb67360d97216134de8d14c96ce28b876fc63f7377a570e16eb0ce3976"),
        ("5-lizard", "rrprrrp777777rrrppprp6666671", (30, 44, 102118, 7), "a6c2cdb3",
         "0252f0cb786a23d2a2896173c39a6feb94f499588b194eac3e5c0729c7566397"),
        ("5-return", "p23p33333rrpphrp9", (49, 28, 92593, 13), "bb95a176",
         "8bd34c59b56b93fddfdfcb68abfd985988d4420f354773f22dddbfc3fb0e49c3"),
        ("4-return", "ppp4445rrrrphrrrrppp9", (36, 26, 93518, 13), "8290f03a",
         "0b17eafe39b274f57654340d4b51ebe3f1c02e2ec5428fa73c26d63108247e18"),
        ("3-return", "rp1h11", (36, 34, 93818, 1), "fbfa8cc2",
         "782cf0db8587cc13795685405e2433bdaa35b008d287c230352ea658910d66d6"),
        ("3-return", "rp1", (36, 34, 93668, 7), "753a3b8a",
         "440dc8a69e13093fdec8f1e0d45e4580d8c381246d27eac7cb2859e4c4bd88e3"),
        ("3-return", "rrpr", (32, 17, 93718, 13), "86c19e40",
         "441b91217201a990db22febf2f3ca333adfbd63f80e45132f6a9eceb96db8606"),
        ("3-return", "rprph", (29, 42, 93768, 13), "9e60f4e2",
         "d8219246aa4e3c887ea1cdc045c1263adbe70f975717ce6c3f29b02fc1d8974f"),
        ("3-return", "prpppp", (28, 36, 93818, 13), "1c5bfd7b",
         "1b322e174c17ba7f099f71ed4478217bca725459b7b9f5a24c8062cb370348e9"),
        ("3-return", "rrppprr", (17, 20, 93868, 9), "bf99c711",
         "6752973608aa60ba144e451327b35fe138e83c4706ef295458e5f007624d2b18"),
        ("3-return", "rrppprp1pp49", (9, 14, 94043, 13), "12456d98",
         "a2662815048482ae2ea280d503902fa1366d6e18686d0a65aee66a177636c9f5"),
        ("3-return", "rrprp", (23, 13, 93768, 13), "9e60f4e2",
         "bff0418756741165c5b033b3c11471376b333325701ff31fd376cc903ac14503"),
        ("3-return", "rrppprpp", (13, 25, 93918, 13), "00ba9eee",
         "feca4ab5a9750fa128dd6daa96672e6fd1c1b6cc83b9c8babe1046a791026ec3"),
        ("3-return", "p", (30, 35, 93568, 13), "6cd03dc5",
         "82c3371b033acb34ffd0977fdc08ebb9b95b3441763d30c6dd9529617cb2d8c1"),
        ("4-return", "ppp4rpp", (46, 53, 92918, 9), "fddaeba3",
         "fcf2b43c07c739cdf16a42507cd259528851e42b5eeca76c2c416afe478b5782"),
        ("5-return", "pp", (29, 39, 92043, 11), "a901e58f",
         "b99dfeee930fdaeb1815527e5007ef3ebbdbca835d3e3a8a21fc7f1eb7be8cb6"),
        ("6-return", "rrphrp", (12, 48, 91768, 13), "243d1a12",
         "1b9e8d41d0c7573f3e1a7418c1244613ba9a7ad527723e111d0de7930e45f0ec"),
        ("7-return", "rpphrphrhp1889", (31, 30, 91468, 13), "0533bd8a",
         "b65d1f5de801dfb2badca6aae96b14c05ce517fc436c7ec5f1a2748cee6e6e13"),
        ("8-return", "r", (2, 40, 90693, -6), None,
         "38833bbb2992e499cec6257065011abbcbfa87c87285c207fe02783c7a9d6378"),
        ("19-return", "p", (15, 5, 85043, 5), "62766440",
         "2f6e019248c68a50ae025d88d24b03f9c904764dc13536651b7cbd9723b86993"),
        ("21", "h9x", (21, 8, 49936, 9), "73e3031f",
         "0352a62f9779aed8fe43b95b25681c4d8470f6dbf9e6bfdd6e65a69f875b5d3e"),
        ("21", "h922q33111111", (44, 5, 51245, -45), None,
         "e21d4306de02cfcb9a14d976c6218f891177734a91f8827af87729469ca3479d"),
        ("21", "h333554557776677777", (16, 15, 50604, -33), None,
         "f7fcfde0ca4cfc325ffa80b97733217dc3441b76b1dc53f35292f846c6437157"),
    ]
    for name, actions, expected, random_state, map_hash in cases:
        fixture = Path(__file__).with_name("fixtures") / f"fresh-equipped{name}.sav.gz"
        save = gzip.decompress(fixture.read_bytes())
        game = api.request(base, "/api/2/games/load", save, "application/octet-stream")
        route = "/api/2/games/" + game["id"]
        maps = hashlib.sha256()
        found_door = False
        for turn, action in enumerate(actions):
            if action == "c":
                api.request(base, route + "/spells/cast", {"index": 7, "continueOverdraw": False})
                targets = {"27-dragon": (18, 27), "18-east": (32, 35), "17-giant": (28, 17), "10-statue": (32, 5), "6-berserker": (39, 19), "6-ogres": (42, 32), "7-gray": (60, 45), "7-blue": (57, 34), "10-ogre": (46, 50), "10-thief": (50, 50), "11-rat": (41, 38), "27-green": (23, 24)}
                x, y = targets.get(name, (17, 14) if turn == 3 else (15, 15))
                result = api.request(base, route + "/spells/target", {"x": x, "y": y})
                if name == "27-green":
                    assert result["messages"] == ["The Cold Bolt hit the Very Old Green Dragon!",
                                                  "The Very Old Green Dragon lashes you!",
                                                  "The Very Old Green Dragon tramples you!"]
            elif action == "m" and name == "27-ice-return":
                api.request(base, route + "/spells/cast", {"index": 16, "continueOverdraw": False})
                result = api.request(base, route + "/spells/target", {"x": 26 if turn == 3 else 29, "y": 36})
                if turn == 5:
                    assert result["messages"] == ["The Lightning Bolt hit the Frost Giant!",
                                                  "The Frost Giant throws an iceball at you and hits!"]
            elif action == "m" and name == "27-gate-restart":
                api.request(base, route + "/spells/cast", {"index": 16, "continueOverdraw": False})
                x, y = [(31, 42), (31, 38), (32, 34), (34, 34), (34, 35), (33, 36),
                        (31, 36), (30, 36), (28, 36)][actions[:turn].count("m")]
                result = api.request(base, route + "/spells/target", {"x": x, "y": y})
                assert result["messages"][0] == "The Lightning Bolt hit Surtur!"
                if turn == 32:
                    saved = api.request(base, route + "/save", binary_response=True)
                    resumed = api.request(base, "/api/2/games/load", saved, "application/octet-stream")
                    route = "/api/2/games/" + resumed["id"]
            elif action == "m" and name == "27-lightning-gates":
                api.request(base, route + "/spells/cast", {"index": 16, "continueOverdraw": False})
                y = {6: 39, 7: 37, 9: 35, 11: 33}[turn]
                result = api.request(base, route + "/spells/target", {"x": 31, "y": y})
                assert result["messages"][0] == "The Lightning Bolt hit Surtur!"
                assert ("Surtur opens a gate!" in result["messages"]) == (turn in (7, 9))
            elif action == "m" and name == "27-blue":
                api.request(base, route + "/spells/cast", {"index": 3, "continueOverdraw": False})
                x, y = {0: (34, 16), 2: (35, 15), 3: (36, 14)}[turn]
                result = api.request(base, route + "/spells/target", {"x": x, "y": y})
                assert result["messages"] == ["The Magic Arrow hit the Adult Blue Dragon!"]
            elif action == "t":
                result = api.request(base, route + "/site?action=53&x=51&y=59", {})
                assert result["message"].endswith("You failed to disarm the trap." if turn == 5 else "You disarmed the trap.")
                assert result["state"]["experience"] == (40 if turn == 5 else 44)
            elif action in "hrpd":
                spell = {"h": 0, "r": 21, "p": 4, "d": 9}[action]
                result = api.request(base, route + "/spells/cast", {"index": spell, "continueOverdraw": False})
            else:
                result = api.request(base, route + "/move", {"action": int({"q": 42, "x": 10}.get(action, action))})
            state = result["state"]
            if expected[:2] == (25, 58) and turn == 63:
                assert state["health"] == 2
                assert result["message"] == "The Hill Giant throws a boulder at you and hits!"
            if name == "20" and actions.endswith("x") and turn == 8:
                assert result["message"] == "The Stone Giant throws a boulder at you and hits!"
            if name == "21" and expected[:2] == (28, 23):
                if turn == 32:
                    assert result["message"] == "You feel faster"
                if turn == 57:
                    assert result["message"] == "You see a door smashed open!"
            if name == "22" and actions.endswith("x"):
                assert state["level"] == (22 if action == "x" else 21)
            if name == "26" and actions.startswith("9x"):
                assert state["level"] == (25 if action == "9" else 26)
                if turn == 29:
                    assert result["message"] == "The Hill Giant throws a boulder at you and misses!"
                if turn == 37:
                    assert result["message"] == "The Vampire touches you!" and state["maximumHealth"] == 6
            if name == "27" and actions == "5" * 7 and turn == 3:
                assert result["message"] == "You are hit by an arrow!"
            if name == "27" and actions == "99" and turn == 1:
                assert state["maximumHealth"] == 1
                assert result["message"] == "You missed the Vampire!\nThe Vampire touches you!"
            if name == "27" and action == "1" and turn == 1:
                assert result["message"] == "You are sprayed with acid!"
            if actions == "22232877" and turn == 6:
                assert state["health"] == 3
                assert result["message"] == "You trigger a hidden glyph!\nYou are hit by Lightning!"
            if name == "22" and actions == "44443" and turn == 0:
                assert state["health"] == 3 and result["message"] == "The Horned Devil burns you!"
            if actions == "h9x":
                assert state["level"] == (21, 20, 21)[turn]
            if actions == "9x9x":
                assert state["level"] == (17, 18, 17, 17)[turn]
                if turn == 3:
                    assert result["message"] == "You missed the Evil Warrior!"
            if name == "18" and turn >= 18:
                assert state["health"] == (5, 1, -8)[turn - 18]
            if name == "14" and turn == 0:
                assert state["mana"] == 1
                assert result["message"] == "You trigger a hidden glyph!\nYou lose  Mana"
            if action == "q" and result["message"] == "You find a secret door!":
                found_door = True
            maps.update(hashlib.sha256(base64.b64decode(state["map"])).digest())
            scene = api.request(base, route + "/scene")
            if name == "2-helm" and turn == 8:
                assert result["message"].splitlines() == ["You feel less resistant to Acid!"] * 3
            if name == "3-helm" and turn == 15:
                assert [(op["kind"], op["resourceId"]) for op in scene["operations"]
                        if (op["x"], op["y"]) == (36 * 32, 26 * 32)] == [(1, 0x9000), (2, 5)]
            if name == "21-wolf" and actions == "rph45p3p8rp7" and turn == 11:
                assert base64.b64decode(state["attributes"]) == bytes.fromhex("3c3c3c322e3c3a26")
                assert result["message"].splitlines() == [
                    "You missed the Eerie Ghost!", "The Water Elemental buffets you!",
                    "The Eerie Ghost touches you!", "You feel clumsier!",
                    "You feel less resistant to Acid!", "You feel less resistant to Acid!"]
            if name == "27-wizard-teleport" and turn == 7:
                assert result["messages"] == ["You feel more resistant to Acid!", "The Wizard casts Teleport!"]
            if name == "27-dragon" and actions == "ccccp":
                assert state["health"] == (34, 34, 34, 32, 30)[turn]
            if name == "27-dragon" and actions == "cc3" and turn == 2:
                assert result["message"].splitlines() == [
                    "The Very Old Green Dragon's scaly hide deflects your blow.",
                    "The Very Old Green Dragon bites you!",
                    "The Very Old Green Dragon attacks you 2 times and claws you 2 times!",
                ] + ["You feel less resistant to Acid!"] * 7
            if name == "27-return" and turn < 5:
                assert state["mana"] == 10 + turn * 2
            if name == "21-wolf" and action == "x":
                assert state["level"] == 22 and state["mana"] == 11
            if name == "21-wolf" and actions == "rrr":
                assert state["health"] == (28, 22, 14)[turn]
                assert result["messages"] == ["You feel more resistant to Acid!",
                    "The Wolf-Man attacks you 2 times and claws you 2 times!" if turn == 1 else "The Wolf-Man hits you!"]
            if name == "18-east" and actions == "p4rpccc7" and turn == 5:
                assert result["messages"] == ["The Cold Bolt hit the Necromancer!",
                                              "The Necromancer casts Summon Monster!",
                                              "The Necromancer casts Summon Undead!"]
            if name == "18-east" and actions == "p4rpccc7" and turn == 6:
                assert result["messages"] == (["The Cold Bolt hit the Necromancer!"] +
                                              ["The Necromancer hits you!"] * 2 + ["The Wizard hits you!"] * 2)
            if name == "18-east" and actions == "p4rpccc7" and turn == 7:
                assert result["message"].splitlines() == [
                    "You missed the Necromancer!", "The Necromancer casts Phase Door!",
                    "The Wizard hits you!", "The Wizard hits you!", "You feel less resistant to Acid!"]
            if name == "18-east" and actions == "rp6pprp6" and turn == 7:
                assert [(op["kind"], op["resourceId"]) for op in scene["operations"]
                        if (op["x"], op["y"]) == (34 * 32, 52 * 32)] == [(1, 0x9200), (2, 11)]
            if name == "18-east" and actions == "p4rp7" and turn == 4:
                assert result["message"] == "You missed the Necromancer!\nThe Necromancer hits you!"
            if name == "17-giant" and actions == "ppp46" and turn == 4:
                assert result["message"] == "The Hill Giant narrowly escapes your slashing attack.\nThe Hill Giant hits you!"
            if name == "17-giant" and turn == 19:
                assert state["experience"] == 474 and state["health"] == 1
                assert result["messages"] == ["The Cold Bolt hit the Hill Giant!",
                                              "The Hill Giant falls dead with a mighty crash!"]
            if name == "16-lizard":
                assert result["message"] == (
                    "The Huge Lizard bites you!",
                    "You missed the Huge Lizard!",
                    "You slash the Huge Lizard, opening a bloodless cut.\nThe Huge Lizard bites you!",
                )[turn]
            if name == "15-bear" and turn == 2:
                assert result["message"] == "The Cave Bear avoids your blow.\nThe Cave Bear bites you!"
            if name == "14-magma" and turn == 6:
                assert result["message"] == "The Magma Elemental dodges your swing!\nThe Magma Elemental hits you!"
            if name == "13-slime":
                attack = ("", "You hit the Slime!\nThe Slime is immune to the attack!\n",
                          "You hit the Slime!\nThe Slime is immune to the attack!\n",
                          "You miss the Slime by a league!\n")[turn]
                assert result["message"] == attack + "The Slime hit you!\nYou are covered with acid!\nYou resist the attack!"
            if name == "12-north" and turn == len(actions) - 1:
                if actions == "php3":
                    assert result["message"] == "You missed the Goblin Fighter!\nThe Goblin Fighter hits you!"
                elif actions == "rrrrp3p5ppp":
                    assert result["messages"] == ["You feel a tug on your purse"]
                    assert state["wallet"] == game["state"]["wallet"] == 2420
                    assert any(op.get("x") == 26 * 32 and op.get("y") == 47 * 32 and
                               op.get("resourceId") == 335 for op in scene["operations"])
                else:
                    assert result["messages"] == ["The Two Headed Giant attacks you 2 times and hits you 2 times!"]
            if name == "11-white" and turn == 4:
                assert result["message"] == "You missed the White Wolf!\nThe White Wolf bites you!"
            if name == "11-ogre" and turn >= 2:
                assert result["message"] == (
                    "You hit the Huge Ogre!\nThe Huge Ogre hits you!",
                    "The Huge Ogre barely deflects your strike.",
                    "You hit the Huge Ogre!\nThe Huge Ogre missed you!",
                )[turn - 2]
            if name == "10-statue" and turn == 5:
                assert state["experience"] == 314 and state["mana"] == 3
                assert result["message"] == ("You hit the Animated Bronze Statue!\nThe Eerie Ghost touches you!\n"
                                             "You feel weaker!\nThe Animated Bronze Statue hits you!")
            if name == "8-east" and turn == len(actions) - 1:
                assert state["mana"] == 9
                if actions == "pp7":
                    assert result["message"] == "You missed the Huge Ogre!\nThe Huge Ogre hits you!"
                elif actions == "rp8":
                    assert any(op.get("x") == 59 * 32 and op.get("y") == 53 * 32 and
                               op.get("resourceId") == 372 for op in scene["operations"])
            if name == "6-detect":
                assert result["message"] == "You feel less resistant to Acid!\n" * 3 + "You sense traps"
                assert state["mana"] == 13
            if name == "6-berserker" and turn == 1:
                assert result["message"] == ("You missed the Berserker!\n"
                                             "The Berserker attacks you 2 times and hits you 2 times!")
            if name == "6-white" and turn == 4:
                assert state["health"] == 21
                assert result["message"] == ("You smite the Young Adult White Dragon, driving it back a step.\n"
                                             "The Young Adult White Dragon lashes you!\nThe Young Adult White Dragon tramples you!")
            if name == "6-white" and turn == 5:
                assert result["message"] == ("The Young Adult White Dragon avoids your blow.\n"
                                             "The Young Adult White Dragon bites you!\n"
                                             "The Young Adult White Dragon attacks you 2 times and claws you 2 times!")
            if name == "6-ogres" and turn == 11:
                assert state["experience"] == 261 and state["mana"] == 1
                assert "The Huge Ogre is dead!" in result["message"]
                assert any((op["x"], op["y"], op["resourceId"]) == (40 * 32, 32 * 32, 318)
                           for op in scene["operations"])
            if name == "6-ogres" and actions == "555":
                assert state["health"] == (16, 3, 3)[turn]
                assert result["message"] == (
                    "You hit the Huge Ogre!\nThe Huge Ogre hits you!",
                    "You hit the Huge Ogre in the arm!\nThe Huge Ogre hits you!\nThe Huge Ogre hits you!",
                    "The Huge Ogre evades your swing!",
                )[turn]
            if name == "6-corpse" and turn == 13:
                assert any((op["x"], op["y"], op["resourceId"]) == (40 * 32, 32 * 32, 28)
                           for op in scene["operations"])
            if name == "6-corpse" and 2 <= turn <= 4:
                reply = "The Walking Corpse is destroyed!" if turn == 4 else "The Walking Corpse hits you!"
                assert result["message"] == "You hit the Walking Corpse!\n" + reply
                assert state["health"] == (25, 18, 18)[turn - 2]
                assert state["experience"] == (240 if turn == 4 else 233)
            if name == "7-gray" and turn == 3:
                assert result["message"].splitlines() == ["You hit the Gray Wolf in the leg!"] + [
                    "You feel less resistant to Acid!"] * 2
            if name == "7-gray" and turn == 6:
                assert result["messages"] == ["The Cold Bolt hit the Gray Wolf!", "The Gray Wolf is dead!"]
                assert state["experience"] == 208 and state["mana"] == 8
            if name == "7-blue" and turn == 26:
                assert result["messages"] == ["The Cold Bolt hit the Young Blue Dragon!", "The Young Blue Dragon is dead!"]
                assert state["experience"] == 197 and state["mana"] == 10
            if name == "7-blue" and action == "1" and turn == 24:
                assert state["health"] == 18
                assert result["message"] == ("You miss the Young Blue Dragon by a league!\n"
                                             "The Young Blue Dragon lashes you!\nThe Young Blue Dragon tramples you!\n"
                                             "You feel less resistant to Acid!\nYou feel less resistant to Acid!")
            if name == "7-blue" and action == "1" and turn == 25:
                assert result["message"] == ("You missed the Young Blue Dragon!\nThe Young Blue Dragon bites you!\n"
                                             "The Young Blue Dragon attacks you 2 times and claws you 2 times!")
            if name == "8-thief":
                assert state["wallet"] == (2630 if turn < 3 else 2420)
                if turn == 3:
                    assert result["message"].endswith("Your purse feels lighter...") and state["health"] == 26
                    if actions == "php2r":
                        assert any((op["x"], op["y"], op["resourceId"]) == (24 * 32, 6 * 32, 6)
                                   for op in scene["operations"])
                    else:
                        assert result["message"].startswith("You missed the Smirking Sneak Thief!")
                if turn == 4:
                    if action == "r":
                        assert result["messages"][-1] == "The Thief vanishes!"
                    else:
                        assert result["message"] == ("You stumble and miss the Smirking Sneak Thief, cleaving the air.\n"
                                                     "The Thief vanishes!")
            if name == "9-corpse" and turn == 10:
                assert result["message"] == ("You strike a ringing blow against the Gray Wolf, which stumbles under your assault.\n"
                                             "The Gray Wolf bites you!\nThe Tunnel Wight touches you!\nYou feel frailer!")
                assert base64.b64decode(state["attributes"]) == bytes([60, 60, 60, 50, 37, 60, 54, 38])
            if name == "9-corpse" and 2 <= turn <= 4:
                assert result["message"] == (
                    "The Walking Corpse staggers from your furious assault.",
                    "You hit the Walking Corpse!\nThe Walking Corpse hits you!",
                    "You hit the Walking Corpse in the chest!\nThe Walking Corpse is destroyed!",
                )[turn - 2]
                assert state["experience"] == (170 if turn < 4 else 177)
            if name == "10-ogre" and turn == 12:
                assert result["message"] == "You hit the Huge Ogre in the chest!\nThe Huge Ogre missed you!"
            if name == "10-ogre" and turn == 15:
                assert result["messages"] == ["The Cold Bolt hit the Huge Ogre!", "The Huge Ogre is dead!"]
                assert state["experience"] == 170 and state["mana"] == 9
            if name == "10-thief":
                assert state["wallet"] == (2841 if turn < 4 else 2630)
                if turn == 4:
                    assert result["messages"] == ["You feel healthier!", "Your purse feels lighter..."]
                if turn == 5:
                    assert result["messages"] == ["You feel more resistant to Acid!", "The Thief vanishes!"]
                if turn == 15:
                    assert result["message"] == "You missed the Bandit!\nThe Bandit fires an arrow at you and hits!"
                if turn == 18:
                    assert result["messages"] == ["The Cold Bolt hit the Bandit!", "The Bandit is dead!"]
                    assert state["experience"] == 156 and state["mana"] == 5
            if name == "11-rat" and turn == 14:
                assert result["messages"] == ["The Cold Bolt hit the Rat-Man!", "The Rat-Man is dead!"]
                assert state["experience"] == 146
            if name == "11-rat" and turn == 18:
                assert result["message"] == "The Dust Elemental dodges your clumsy blow!\nThe Dust Elemental buffets you!"
            if name == "11-rat" and 4 <= turn <= 10:
                strike = {7: "The Rat-Man catches your blow on its shield.",
                          10: "The Rat-Man cringes from your strike behind its shield."}
                reply = "The Rat-Man hits you!" if turn == 10 else "The Rat-Man missed you!"
                assert result["message"] == strike.get(turn, "You missed the Rat-Man!") + "\n" + reply
                assert state["health"] == (23 if turn == 10 else 26)
            if name == "13-viper":
                assert result["message"] == ("Your swing goes wide!\nThe Viper missed you!",
                                             "You deal the Viper a solid blow!\nThe Viper is dead!")[turn]
                assert state["experience"] == (131, 136)[turn]
            if name == "14-ascent" and actions == "rpppp" and turn == 4:
                assert any((op["x"], op["y"], op["resourceId"]) == (15 * 32, 34 * 32, 11)
                           for op in scene["operations"])
            if name == "19-wall" and actions == "prh66" and turn == 4:
                assert any((op["x"], op["y"], op["resourceId"]) == (14 * 32, 13 * 32, 344)
                           for op in scene["operations"])
            if name == "23-red":
                assert any((op["x"], op["y"], op["resourceId"]) == (25 * 32, 52 * 32, 321)
                           for op in scene["operations"])
        if name == "27-frost" and actions == "456rpppp":
            assert result["message"] == "The Frost Giant throws an iceball at you and hits!"
        if name == "27-wizard-phase":
            assert result["message"] == "The Wizard blocks your swing!\nThe Wizard casts Phase Door!"
        if name == "20" and expected[:2] == (34, 11):
            assert result["message"] == "You trigger a hidden glyph!\nYou are hit by Lightning!"
        if name == "19" and expected[:2] == (21, 56):
            assert result["message"] == "The Spectre avoids your blow.\nThe Spectre missed you!"
        if name == "19" and expected[:2] == (24, 19):
            assert state["mana"] == -6
            assert result["message"] == ("You stumble and miss the Abyss Wraith, cleaving the air.\n"
                                         "The Abyss Wraith touches you!\nYou lose  Mana")
        if actions == "9":
            assert state["level"] == (17 if name == "18-north" else 18)
        if name == "21" and expected[:2] == (28, 23):
            assert not found_door
        elif "q" in actions and expected != (25, 58, 39276, -8) and not actions.startswith("qq666"):
            assert found_door
        if expected[:2] == (42, 20):
            assert result["message"] == "You are hit by an arrow!"
        if expected[:2] == (20, 44):
            assert result["message"] == "You see a door smashed open!\nYou are interrupted!"
        if name == "18-north" and actions == "55555":
            assert base64.b64decode(state["attributes"]) == bytes([60, 60, 60, 50, 56, 60, 60, 48])
            assert result["message"].endswith("The Evil Warrior hits you!")
        if name == "11":
            assert state["wallet"] == game["state"]["wallet"] == 3568
        assert maps.hexdigest() == map_hash, (name, actions, maps.hexdigest(), map_hash)
        assert (state["x"], state["y"], state["clock"], state["health"]) == expected, (name, actions, expected, state["health"], result["message"])
        if expected[:2] in ((40, 9), (49, 42)):
            assert result["message"] == "You trigger a hidden glyph!"
        if name == "7-wolf" and actions.endswith("4p8"):
            assert result["message"] == "You missed the Eerie Ghost!\nThe Eerie Ghost touches you!\nYou feel weaker!"
            assert base64.b64decode(state["attributes"]) == bytes([60, 60, 60, 50, 49, 60, 60, 43])
        if name == "27-bronze" and actions == "r122":
            assert result["message"] == "You missed the Abyss Fiend!\nThe Abyss Fiend burns you!"
        if name == "7-wolf" and actions == "h":
            assert result["messages"] == ["You feel healthier!", "The Gray Wolf attacks you 2 times and claws you 2 times!"]
        if name == "7-wolf" and actions == "hphp67r":
            assert result["messages"][-1] == "The Thief vanishes!"
            assert state["wallet"] == 2841
        if name == "6-south" and actions == "234":
            assert result["message"] == "You missed the Hill Giant!\nThe Hill Giant throws a boulder at you and hits!"
        if name == "5-lizard" and actions.endswith("1"):
            assert result["message"] == "You missed the Brown Bear!\nThe Brown Bear bites you!"
        if name == "3-return" and actions == "rp1h11":
            assert result["message"] == ("You hit the Giant Red Ant!\n"
                                         "The Wolf-Man attacks you 2 times and claws you 1 time!\n"
                                         "The Giant Red Ant bites you!")
        if name == "3-return" and actions == "rp1":
            assert result["message"] == "You missed the Giant Red Ant!\nThe Giant Red Ant bites you!"
        if expected[:2] == (43, 6):
            assert result["message"] == ("You hit the Young Adult White Dragon!\n"
                                         "The Young Adult White Dragon lashes you!\n"
                                         "The Young Adult White Dragon tramples you!")
        if expected[:2] == (46, 51):
            assert state["maximumHealth"] == 8
        if random_state is None:
            assert state["health"] <= 0
            assert result["message"] == {
                (6, 23): ("You feel healthier!\nThe Ice Devil bites you!\nThe Ice Devil lashes you!\n"
                          "The Ice Devil attacks you 2 times and claws you 2 times!"),
                (10, 4): "The Very Old White Dragon lashes you!\nThe Very Old White Dragon tramples you!",
                (31, 54): "The Water Elemental buffets you!\nThe Water Elemental buffets you!",
                (14, 15): ("The Cold Bolt hit the Ancient Blue Dragon!\nThe Ancient Blue Dragon bites you!\n"
                           "The Ancient Blue Dragon attacks you 2 times and claws you 1 time!\n"
                           "The Ancient Blue Dragon lashes you!\nThe Ancient Blue Dragon tramples you!"),
                (8, 1): ("You missed the Ice Devil!\nThe Ice Devil bites you!\nThe Ice Devil lashes you!\n"
                         "The Ice Devil attacks you 2 times and claws you 2 times!"),
                (25, 27): "The Wizard casts Summon Monster!\nThe Wizard casts Fire Bolt!",
                (34, 18): "The Adult Blue Dragon breathes Lightning!",
                (33, 46): "The Water Elemental dodges your attack!\nThe Water Elemental buffets you!",
                (45, 45): "You feel more resistant to Acid!\nThe Bull-Man hits you!",
                (36, 10): "The Young Red Dragon lashes you!\nThe Young Red Dragon tramples you!",
                (33, 4): ("You miss the Young Red Dragon by a league!\n"
                          "The Young Red Dragon lashes you!\nThe Young Red Dragon tramples you!"),
                (60, 45): "You strike sparks from the Evil Warrior's armor.\nThe Evil Warrior hits you!",
                (2, 40): "You feel more resistant to Acid!" + "\nThe Dust Elemental buffets you!" * 2,
                (11, 6): "The Very Old Blue Dragon lashes you!\nThe Very Old Blue Dragon tramples you!",
                (44, 5): ("You missed the Ancient White Dragon!\nThe Ancient White Dragon lashes you!\n"
                          "The Ancient White Dragon tramples you!\nThe Ancient White Dragon bites you!\n"
                          "The Ancient White Dragon attacks you 2 times and claws you 1 time!"),
                (16, 7): ("The Horned Devil ignores your puny attack.\nThe Horned Devil bites you!\n"
                          "The Horned Devil lashes you!\n"
                          "The Horned Devil attacks you 2 times and claws you 1 time!"),
                (43, 45): "The Fire Elemental burns you!",
                (35, 41): "The Spectre hits you!",
                (28, 22): "The Ancient Green Dragon lashes you!\nThe Ancient Green Dragon tramples you!",
                (21, 11): "The Horned Devil burns you!",
                (16, 15): "You missed the Necromancer!" + "\nThe Water Elemental buffets you!" * 2,
                (17, 57): "You missed the Hill Giant!\nThe Hill Giant throws a boulder at you and hits!",
                (5, 13): "The Stone Giant throws a boulder at you and hits!",
                (25, 58): "The Hill Giant hits you!\nYou are interrupted!",
                (24, 43): "You hit the Animated Iron Statue!\nThe Animated Iron Statue hits you!",
                (40, 27): ("You missed the Young Adult Green Dragon!\n"
                           "The Young Adult Green Dragon lashes you!\n"
                           "The Young Adult Green Dragon tramples you!"),
                (31, 48): ("You missed the Dust Elemental!\nThe Dust Elemental buffets you!\n"
                           "The Dust Elemental buffets you!"),
                (37, 4): "The Dust Elemental buffets you!",
                (37, 21): ("You missed the Evil Warrior!\nThe Eerie Ghost missed you!\n"
                           "The Evil Warrior hits you!"),
                (5, 59): ("You missed the Spiked Devil!\nThe Spiked Devil lashes you!\n"
                          "The Spiked Devil attacks you 2 times and claws you 1 time!"),
                (46, 51): ("You missed the Vampire!\nThe Vampire touches you!\n"
                           "The Hill Giant throws a boulder at you and hits!"),
                (53, 57): "You fell into a pool of water!",
                (10, 27): "The Wizard evades your clumsy blow!" + "\nThe Wizard hits you!" * 2,
                (4, 35): "You are sprayed with acid!",
                (4, 37): "You missed the Vampire!\nThe Vampire touches you!",
                (55, 51): "You missed the Abyss Fiend!" + "\nThe Abyss Fiend hits you!" * 2,
                (45, 40): "You missed the Cave Bear!\nThe Cave Bear bites you!",
                (22, 55): "You missed the Cave Bear!\nThe Cave Bear bites you!",
            }[expected[:2]]
            continue
        saved = api.request(base, route + "/save", binary_response=True)
        start = int.from_bytes(saved[12:14], "little")
        assert saved[start+60:start+64].hex() == random_state
        if name == "2-helm":
            visit = api.request(base, route + "/move", {"action": 7})["state"]
            assert visit["story"]["page"] == 25
            departure = api.request(base, route + "/story/advance", {})
            assert (departure["x"], departure["y"], departure["clock"]) == (28, 23, 184584), departure["clock"]
            download = api.request(base, route + "/save", binary_response=True)
            resumed = api.request(base, "/api/2/games/load", download, "application/octet-stream")
            east = api.request(base, "/api/2/games/" + resumed["id"] + "/move", {"action": 3})["state"]
            assert (east["x"], east["y"], east["clock"]) == (29, 23, 184615)
        if name == "10-helm":
            assert state["level"] == 9 and saved.count(bytes.fromhex("dbb40200020101ff2d152d15")) == 1
        if name == "19-helm":
            # CASTLE2 preserves the following Tunnel Wight's deadline and target on the arrival stair.
            assert state["level"] == 18 and saved.count(bytes.fromhex("599b0200030101ff060b060b")) == 1
        if name == "7-wolf" and actions == "hphp67r":
            restored = api.request(base, "/api/2/games/load", saved, "application/octet-stream")["state"]
            assert restored["wallet"] == 2841 and restored["map"] == state["map"]
        if name == "3-return" and state["level"] == 2:
            for steps, arrival, digest in (
                ("433555555555", (1, 12, 0, 94343), "2b6c65d7ce7ad16bbab8ab4aed14263d2020b124a7bf1dc80d896e242b6faec4"),
                ("4" * 39, (0, 20, 0, 95318), "97837bd9cddaeb37cd538399fe0530e0266ceec9cf8d6002d8b05b3b8b0fb4e2"),
            ):
                restored = api.request(base, "/api/2/games/load", saved, "application/octet-stream")
                route = "/api/2/games/" + restored["id"]
                trace = hashlib.sha256()
                for step in steps:
                    state = api.request(base, route + "/move", {"action": int(step)})["state"]
                    trace.update(hashlib.sha256(base64.b64decode(state["map"])).digest())
                    api.request(base, route + "/scene")
                assert trace.hexdigest() == digest
                assert (state["level"], state["x"], state["y"], state["clock"]) == arrival
                saved = api.request(base, route + "/save", binary_response=True)
                start = int.from_bytes(saved[12:14], "little")
                assert saved[start+60:start+64].hex() == random_state
            town = api.request(base, "/api/2/games/load", saved, "application/octet-stream")["state"]
            assert (town["level"], town["health"], town["mana"], town["wallet"]) == (0, 13, 11, 3568)
            assert town["map"] == state["map"]
            # Visiting the other merchants first determines the last shop's stock.
            from check_fresh_episode_two_browser import KEEP_APPROACH
            def walk(steps):
                for step in steps:
                    result = api.request(base, route + "/move", {"action": int(step)})
                return result["state"]

            shop = walk(KEEP_APPROACH + "3333311" + "555511" + "33311555511" * 3 + "333115555")
            book = next(item for item in shop["merchant"]["stock"] if item["name"] == "Spell Book: Magic Arrow")
            bought = api.request(base, route + "/merchant/buy", {"handle": book["handle"]})["state"]
            assert bought["wallet"] == 3152
            back = "".join(str((int(key) + 3) % 8 + 1) for key in reversed(KEEP_APPROACH))
            keep = walk("11" + "7" * 17 + back + "8" * 39 + "1")
            assert (keep["level"], keep["clock"]) == (2, 99518)
            result = api.request(base, route + "/items/use", {"handle": keep["bag"][0]["handle"]})
            assert result["messages"][0] == "You learn the spell of Magic Arrow"
            assert result["messages"][1:] == ["You feel less resistant to Acid!"] * 5
            saved = api.request(base, route + "/save", binary_response=True)
            restored = api.request(base, "/api/2/games/load", saved, "application/octet-stream")
            learned = restored["state"]
            assert not learned["bag"] and learned["clock"] == 99618
            assert any(spell["name"] == "Magic Arrow" and spell["canCast"] for spell in learned["spells"])
            route = "/api/2/games/" + restored["id"]
            walk("11111111778")
            stairs = api.request(base, route + "/save", binary_response=True)
            restored = api.request(base, "/api/2/games/load", stairs, "application/octet-stream")
            route = "/api/2/games/" + restored["id"]
            arrival = api.request(base, route + "/move", {"action": 10})["state"]
            assert (arrival["level"], arrival["x"], arrival["y"], arrival["clock"]) == (3, 11, 5, 99918)
            assert hashlib.sha256(base64.b64decode(arrival["map"])).hexdigest() == (
                "fbde3ae038d938f6c2fc9837b878999896a3ed26e76fa2f4392b6dd490cfabdb")
            api.request(base, route + "/scene")
            floor = api.request(base, route + "/save", binary_response=True)
            start = int.from_bytes(floor[12:14], "little")
            assert floor[start+60:start+64].hex() == "e5bd9c30"
            for response in ["The Slime missed you!"] * 2 + ["The Slime is dead!"]:
                api.request(base, route + "/spells/cast", {"index": 3, "continueOverdraw": False})
                shot = api.request(base, route + "/spells/target", {"x": 12, "y": 6})
                assert shot["messages"] == ["The Magic Arrow hit the Slime!", response]
            assert (shot["state"]["clock"], shot["state"]["mana"]) == (100068, 8)
            walk([3, 10])
            level_four = api.request(base, route + "/save", binary_response=True)
            def reload_four():
                game = api.request(base, "/api/2/games/load", level_four, "application/octet-stream")
                return "/api/2/games/" + game["id"]

            route = reload_four()
            trace = hashlib.sha256()
            for x, y in [(11, 16), (10, 17)] + [(9, 17)] * 3:
                api.request(base, route + "/spells/cast", {"index": 3, "continueOverdraw": False})
                shot = api.request(base, route + "/spells/target", {"x": x, "y": y})
                trace.update(hashlib.sha256(base64.b64decode(shot["state"]["map"])).digest())
                api.request(base, route + "/scene")
            assert trace.hexdigest() == "8a46aeed218d15d1217fcc186961cae1885d26ed771f5abae8597b0b5f45de68"
            assert shot["messages"][-1] == "The Giant Trapdoor Spider is dead!"
            assert (shot["state"]["health"], shot["state"]["mana"]) == (3, 3)
            assert shot["state"]["experience"] == 30
            # Healing before Phase Door leaves the Berserker on the old player tile.
            for index in (0, 4, 21):
                cast = api.request(base, route + "/spells/cast", {"index": index, "continueOverdraw": False})
            assert hashlib.sha256(base64.b64decode(cast["state"]["map"])).hexdigest() == (
                "ee4b9bc22adddfa28f72eae89b37307b20cb0bdf4f7c688fb1925bea6abe9919")
            route = reload_four()
            dead = walk("333")
            assert dead["health"] == -2
            assert hashlib.sha256(base64.b64decode(dead["map"])).hexdigest() == (
                "febeea470afb4db3f21c3f448eb5e78f8947fa7eaa0c556cb50a8f30592659bf")
            api.request(base, route + "/scene")
        if name == "27" and expected[:2] == (4, 34):
            state = api.request(base, route + "/site?action=53&x=4&y=35", {})["state"]
            assert (state["characterLevel"], state["experience"], state["clock"]) == (2, 10, 82768)
            assert any(choice["index"] == 4 for choice in state["levelUpChoices"])
            learned = api.request(base, route + "/spells/learn", {"index": 4})["state"]
            assert not learned["levelUpChoices"]
            stream = api.request(base, route + "/save", binary_response=True)
            restored = api.request(base, "/api/2/games/load", stream, "application/octet-stream")["state"]
            assert restored["experience"] == 10 and restored["spells"] == learned["spells"]
            for position in ((8, 42), (4, 37)):
                phase = api.request(base, route + "/spells/cast", {"index": 4, "continueOverdraw": False})["state"]
                assert (phase["x"], phase["y"]) == position
            # CASTLE2 resumes the Wizard with a cleared target row and remembered column.
            upstairs = api.request(base, route + "/move", {"action": 9})["state"]
            assert (upstairs["level"], upstairs["x"], upstairs["y"], upstairs["clock"]) == (26, 45, 51, 82893)
            assert hashlib.sha256(base64.b64decode(upstairs["map"])).hexdigest() == (
                "5290783dd421614f6cc506e9407f70807889ab3f91e67c5f2fceeafe3f16e90d")
            stream = api.request(base, route + "/save", binary_response=True)
            start = int.from_bytes(stream[12:14], "little")
            assert stream[start+60:start+64].hex() == "5589b762"
            # CASTLE2 reveals terrain 42 on Level 25 after the second heal.
            trace = hashlib.sha256()
            for step in "322229hh":
                result = (api.request(base, route + "/spells/cast", {"index": 0, "continueOverdraw": False})
                          if step == "h" else api.request(base, route + "/move", {"action": int(step)}))
                terrain = base64.b64decode(result["state"]["map"])
                trace.update(hashlib.sha256(terrain).digest())
                api.request(base, route + "/scene")
            assert trace.hexdigest() == "d4a0cc21f453cd7d6969bcab280868c558088587265c574530a0710ec742f586"
            cell = 3 * (42 * 64 + 51)
            assert terrain[cell:cell+3] == bytes((42, 2, 0))
        if name == "20" and expected[:2] == (20, 34):
            assert found_door and result["message"] == "A cloud of gas surrounds you!\nYou feel slower"
            restored = api.request(base, "/api/2/games/load", saved, "application/octet-stream")
            for current in (route, "/api/2/games/" + restored["id"]):
                trace = hashlib.sha256()
                for turn, step in enumerate("44222222111111" + "2" * 12, 1):
                    moved = api.request(base, current + "/move", {"action": int(step)})
                    slowed = moved["state"]
                    assert slowed["clock"] == 48788 + 37 * turn
                    if turn == 8:
                        assert moved["message"] == "A cloud of gas surrounds you!"
                    if turn == 13:
                        assert moved["message"] == "You are barely missed by a scything blade!"
                    if turn == 21:
                        assert moved["message"] == "You trigger a hidden glyph!" and slowed["health"] == 5
                    if turn == 22:
                        assert moved["message"] == "You are hit by falling rocks!"
                    trace.update(hashlib.sha256(base64.b64decode(slowed["map"])).digest())
                    api.request(base, current + "/scene")
                assert (slowed["x"], slowed["y"], slowed["health"]) == (40, 12, 1)
                assert trace.hexdigest() == "6494b9bdcdef7d91ee51a281a88b492003154e0bb5c8c26f3999139a72eefa1a"
        if name == "20" and actions.endswith("x"):
            assert state["level"] == 19 and result["message"] == "You missed the Stone Giant!"
            restored = api.request(base, "/api/2/games/load", saved, "application/octet-stream")
            for current in (route, "/api/2/games/" + restored["id"]):
                attack = api.request(base, current + "/move", {"action": 10})
                final = attack["state"]
                assert (final["level"], final["clock"], final["health"]) == (19, 43451, -3)
                assert attack["message"] == "You hit the Stone Giant!\nThe Stone Giant hits you!"
                assert hashlib.sha256(base64.b64decode(final["map"])).hexdigest() == (
                    "14b9c59aeffabb6144c2def682a1345436d06e1008650a45567b3ac69fc99d45")
        if name == "19" and expected[:2] == (25, 58):
            api.request(base, route + "/site?action=11&x=26&y=58", {})
            trace = hashlib.sha256()
            for step in "3333333332333333344":
                result = api.request(base, route + "/move", {"action": int(step)})
                state = result["state"]
                if state["x"] == 33:
                    assert result["message"] == "You are barely missed by falling rocks!"
                trace.update(hashlib.sha256(base64.b64decode(state["map"])).digest())
                api.request(base, route + "/scene")
            assert trace.hexdigest() == "a335bda1462acf3b3055088c6eed31be9c0ffdabc609118f127f1d87f5fa1e68"
            assert (state["x"], state["y"], state["clock"], state["health"]) == (44, 59, 41251, 5)
        if expected[:2] == (25, 46):
            opened = api.request(base, route + "/site?action=11&x=24&y=46", {})["state"]
            assert hashlib.sha256(base64.b64decode(opened["map"])).hexdigest() == (
                "0d1423c6155fe5b4a8fe853bed809e062bd365c34447cc8288ebcdf9938378b4")
            attack = api.request(base, route + "/move", {"action": 7})
            final = attack["state"]
            assert (final["x"], final["y"], final["clock"], final["health"]) == (25, 46, 30801, -10)
            assert attack["message"] == ("The Stone Giant dodges your swing!\n"
                                         "The Stone Giant throws a boulder at you and hits!")
            assert hashlib.sha256(base64.b64decode(final["map"])).hexdigest() == (
                "0e1385952e8bcc8b677d1fdc0db2877201c46c675a31a23e5dbafe330a4adc62")
            restored = api.request(base, "/api/2/games/load", saved, "application/octet-stream")
            delayed = "/api/2/games/" + restored["id"]
            api.request(base, delayed + "/move", {"action": 42})
            api.request(base, delayed + "/site?action=11&x=24&y=46", {})
            for clock, health, message, digest in (
                (31401, 9, "The Bull-Man dodges your attack!\nThe Bull-Man hits you!",
                 "a74a87e74c3e6239ec3c8da2b4deba07776eb3b933080f8cd5b151286f8fdbd3"),
                (31451, -5, "You missed the Bull-Man!\nThe Bull-Man attacks you 2 times and hits you 2 times!",
                 "e4e4bb48179a1d6ef1b188e4d3b516c9a19eefe3134578559ee345d82c389cb8"),
            ):
                attack = api.request(base, delayed + "/move", {"action": 7})
                final = attack["state"]
                assert (final["clock"], final["health"], attack["message"]) == (clock, health, message)
                assert hashlib.sha256(base64.b64decode(final["map"])).hexdigest() == digest
            restored = api.request(base, "/api/2/games/load", saved, "application/octet-stream")
            passage = "/api/2/games/" + restored["id"]
            for _ in range(11):
                api.request(base, passage + "/move", {"action": 42})
            api.request(base, passage + "/site?action=11&x=24&y=46", {})
            trace = hashlib.sha256()
            for step in "766655777":
                state = api.request(base, passage + "/move", {"action": int(step)})["state"]
                api.request(base, passage + "/scene")
                trace.update(hashlib.sha256(base64.b64decode(state["map"])).digest())
            assert trace.hexdigest() == "d9b5ee508a29599de41b28123c6a0e23fb9dc68fbace860337d6f8155552ac70"
            assert (state["x"], state["y"], state["clock"], state["health"]) == (18, 51, 37576, 11)
        if actions == "9x9x":
            restored = api.request(base, "/api/2/games/load", saved, "application/octet-stream")
            for current in (route, "/api/2/games/" + restored["id"]):
                attack = api.request(base, current + "/move", {"action": 10})
                final = attack["state"]
                assert (final["level"], final["clock"], final["health"]) == (17, 27926, -1)
                assert attack["message"] == "You hit the Evil Warrior!\nThe Evil Warrior hits you!"
                assert hashlib.sha256(base64.b64decode(final["map"])).hexdigest() == (
                    "d0c41f2b2461b44c13d5c54feca5d8d3f11f8a904d344ec1bb3a5430f92d31a9")
                api.request(base, current + "/scene")


def check_equipped_ghost(base):
    fixture = Path(__file__).with_name("fixtures") / "fresh-equipped10.sav.gz"
    save = gzip.decompress(fixture.read_bytes())
    game = api.request(base, "/api/2/games/load", save, "application/octet-stream")
    route = "/api/2/games/" + game["id"]
    for health, strength, message in [(11, 60, "You feel clumsier!"), (10, 56, "You feel weaker!"),
                                      (-1, 56, "The Young Red Dragon bites you!")]:
        result = api.request(base, route + "/move", {"action": 3})
        state = result["state"]
        assert message in result["message"].splitlines()
        assert state["health"] == health
        assert base64.b64decode(state["attributes"]) == bytes([60, 60, 60, 50, strength, 60, 60, 45])
        api.request(base, route + "/scene")


def check_equipped_nine(base):
    fixture = Path(__file__).with_name("fixtures") / "fresh-equipped9.sav.gz"
    save = gzip.decompress(fixture.read_bytes())
    cases = [
        ("33", (52, 1, 17226, -1),
         "You missed the Gruesome Troll!\nThe Gruesome Troll hits you!",
         "fe568aface377857a981e3af73b73b2839b431d69bbc24fc6915f6ded21189a5"),
        ("43", (54, 2, 17176, -6),
         "The Gruesome Troll hits you!\nThe Slime hit you!\nYou are covered with acid!",
         "cd942441ca9b54d8ceeb798a067897ca21ad26bc817e37835f6d2bcb48154ac9"),
        ("543", (53, 3, 17226, -1),
         "You missed the Air Elemental!\nThe Gruesome Troll attacks you 2 times and hits you 2 times!",
         "d26787ec5596364aa14dbe4f034f281a3ed5af052119263327b0c63e02b9875d"),
    ]
    for actions, expected, message, digest in cases:
        game = api.request(base, "/api/2/games/load", save, "application/octet-stream")
        route = "/api/2/games/" + game["id"]
        for turn, action in enumerate(actions):
            result = api.request(base, route + "/move", {"action": int(action)})
            state = result["state"]
            api.request(base, route + "/scene")
            if actions == "33" and turn == 0:
                assert state["health"] == 4
                assert result["message"] == ("The Gruesome Troll narrowly escapes your slashing attack.\n"
                                             "The Gruesome Troll hits you!")
        assert (state["x"], state["y"], state["clock"], state["health"]) == expected
        assert result["message"] == message
        assert hashlib.sha256(base64.b64decode(state["map"])).hexdigest() == digest


def check_equipped_six(base):
    save = gzip.decompress(Path(__file__).with_name("fixtures").joinpath("fresh-equipped6.sav.gz").read_bytes())
    for escape in (False, True):
        game = api.request(base, "/api/2/games/load", save, "application/octet-stream")
        route = "/api/2/games/" + game["id"]
        actions = [2] * 3 + [1] * 11 + [2] * 2 if escape else [1, 1]
        maps = hashlib.sha256()
        for action in actions:
            result = api.request(base, route + "/move", {"action": action})
            state = result["state"]
            maps.update(hashlib.sha256(base64.b64decode(state["map"])).digest())
            api.request(base, route + "/scene")
        if escape:
            assert maps.hexdigest() == "1351a7bcebc92a0fa7055aad7e06523a1138f0a2df0778667c6bb439321bff59"
            assert (state["x"], state["y"], state["clock"], state["health"]) == (11, 33, 14226, 6)
            stairs = api.request(base, route + "/save", binary_response=True)
            start = int.from_bytes(stairs[12:14], "little")
            assert stairs[start+60:start+64].hex() == "595319b7"
        else:
            assert (state["clock"], state["health"]) == (13901, 0)
            assert result["message"] == "The Gray Wolf evades your attack!\nThe Gray Wolf bites you!"


def check_equipped_return(base):
    landing = gzip.decompress(Path(__file__).with_name("fixtures").joinpath("fresh-equipped5.sav.gz").read_bytes())
    for actions in ("6666688", "77777667777777777777h7777777555555555555666666666555"):
        game = api.request(base, "/api/2/games/load", landing, "application/octet-stream")
        route = "/api/2/games/" + game["id"]
        for key in actions:
            result = (api.request(base, route + "/spells/cast", {"index": 0, "continueOverdraw": False}) if key == "h"
                      else api.request(base, route + "/move", {"action": int(key)}))
            state = result["state"]
            api.request(base, route + "/scene")
            if state["clock"] == 13076:
                assert result["message"].endswith("The Walking Corpse is destroyed!"), result["message"]
                assert state["experience"] == 7
        if actions.startswith("6"):
            assert (state["clock"], state["health"]) == (12601, 0)
            assert result["message"] == "You scratch the Shadow\nThe Shadow hits you!"
        else:
            assert (state["x"], state["y"], state["clock"], state["health"], state["mana"]) == (27, 43, 13801, 6, 3)
            digest = hashlib.sha256(base64.b64decode(state["map"])).hexdigest()
            assert digest == "5702e64dc3e233b53487f461ce994bd8ceeecb35128ce4bd26377a99b3fac479", digest
            stairs = api.request(base, route + "/save", binary_response=True)
            start = int.from_bytes(stairs[12:14], "little")
            assert stairs[start+60:start+64].hex() == "16520e1d"

    save = gzip.decompress(Path(__file__).with_name("fixtures").joinpath("fresh-equipped4.sav.gz").read_bytes())
    game = api.request(base, "/api/2/games/load", save, "application/octet-stream")
    state = game["state"]
    assert (state["level"], state["x"], state["y"], state["clock"]) == (4, 8, 17, 11776)
    assert (state["health"], state["mana"], state["stats"]["armor"]) == (11, 4, 22)
    assert any(spell["index"] == 0 and spell["canCast"] for spell in state["spells"])
    assert hashlib.sha256(base64.b64decode(state["map"])).hexdigest() == (
        "86c53067417a2b9eba4826cfce5d286cf5700312f55c26d948d4fc8a47661683")
    route = "/api/2/games/" + game["id"]
    api.request(base, route + "/scene")
    attack = api.request(base, route + "/move", {"action": 3})
    assert (attack["state"]["health"], attack["state"]["clock"]) == (-10, 11826)
    assert attack["message"] == "You missed the Dust Elemental!" + "\nThe Dust Elemental buffets you!" * 2

    game = api.request(base, "/api/2/games/load", save, "application/octet-stream")
    route = "/api/2/games/" + game["id"]
    for action in [1] * 3 + [3] * 4 + [5] * 4 + [6] + [5] * 11:
        state = api.request(base, route + "/move", {"action": action})["state"]
        api.request(base, route + "/scene")
    assert (state["x"], state["y"], state["health"], state["clock"]) == (11, 30, 9, 12351)
    assert hashlib.sha256(base64.b64decode(state["map"])).hexdigest() == (
        "afe14b50535678df307bc5da9c2fd514cad2619a1819b46852279090a7cdadee")
    stairs = api.request(base, route + "/save", binary_response=True)
    start = int.from_bytes(stairs[12:14], "little")
    assert stairs[start+60:start+64].hex() == "331da3a5"

    # Drop the corridor handle and offset while retaining the later floors.
    broken = bytearray(save)
    table = int.from_bytes(save[28:32], "little")
    broken[table+4:table+8] = bytes(4)
    broken[table+116+36+6:table+116+36+8] = bytes(2)
    try:
        api.request(base, "/api/2/games/load", broken, "application/octet-stream")
    except RuntimeError as error:
        assert "HTTP 400" in str(error) and "Unexpected inactive cache" in str(error)
    else:
        raise AssertionError("Accepted a town return without the Level 1 corridor")


def check_fresh_slime(base):
    market = gzip.decompress(Path(__file__).with_name("fixtures").joinpath("fresh-market-return.sav.gz").read_bytes())
    for descend in (False, True):
        game = api.request(base, '/api/2/games/load', market, 'application/octet-stream')
        route = '/api/2/games/' + game['id']
        state = api.request(base, route + '/move', {'action': 10})['state'] if descend else game['state']
        book = state['bag'][0]
        assert book['canUse'] and book['name'] == 'Spell Book: Heal Minor Wounds'
        result = api.request(base, route + '/items/use', {'handle': book['handle']})
        state = result['state']
        assert not state['bag'] and result['messages'][0] == 'You learn the spell of Heal Minor Wounds'
        assert (state['clock'], state['health']) == ((11676, -4) if descend else (11651, 11))
        if descend:
            assert result['messages'][1:] == ['The Slime missed you!', 'The Slime hit you!', 'You are covered with acid!']
            assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == (
                'a80849d8aa71d108aff63621c9cb639cad192c563c0d5201949c8d0a29d3bc06')
        else:
            learned = api.request(base, route + '/save', binary_response=True)
            restored = api.request(base, '/api/2/games/load', learned, 'application/octet-stream')['state']
            assert not restored['bag'] and any(spell['index'] == 0 and spell['canCast'] for spell in restored['spells'])

    for action, level, tick in [(10, 3, 11576), (9, 2, 11601), (10, 3, 11626)]:
        game = api.request(base, "/api/2/games/load", market, "application/octet-stream")
        route = "/api/2/games/" + game["id"]
        state = api.request(base, route + "/move", {"action": action})["state"]
        api.request(base, route + "/scene")
        assert (state["level"], state["clock"], state["health"], state["stats"]["armor"]) == (level, tick, 6, 22)
        assert state["bag"][0]["name"] == "Spell Book: Heal Minor Wounds"
        market = api.request(base, route + "/save", binary_response=True)
        if tick == 11576:
            assert hashlib.sha256(base64.b64decode(state["map"])).hexdigest() == (
                "a0339202b260e74282c922b3cab688905244669ce0817e38fc0016dd3b0f1e75")
            start = int.from_bytes(market[12:14], "little")
            assert market[start+60:start+64].hex() == "d7544954"

    save = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('fresh-road3.sav.gz').read_bytes())
    for protected in (False, True):
        game = api.request(base, '/api/2/games/load', save, 'application/octet-stream')
        route = '/api/2/games/' + game['id']
        api.request(base, route + '/move', {'action': 3})
        if protected:
            cast = api.request(base, route + '/spells/cast', {'index': 21, 'continueOverdraw': False})
            assert (cast['state']['health'], cast['state']['mana']) == (9, 7)
            assert cast['message'].endswith('You resist the attack!')
        for hp in ([6, 6, 4] if protected else [5, -1]):
            result = api.request(base, route + '/move', {'action': 5})
            assert result['state']['health'] == hp
            api.request(base, route + '/scene')
        state = result['state']
        assert state['clock'] == (3176 if protected else 3076)
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == (
            'd9cb4c7ea16b7d1b4368a4a84344c28973b7312bfadd55069be437e0b12ca567' if protected else
            '8b9cd65228aed21fd6943bbce9372facdef66a71bc28372537188656d73e891a')
        if protected:
            assert 'The Slime is immune to the attack!' in result['message']
            saved = api.request(base, route + '/save', binary_response=True)
            start = int.from_bytes(saved[12:14], 'little')
            assert saved[start+60:start+64].hex() == '9cadd27d'


def check_fresh_north_road(base):
    save = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('fresh-north4.sav.gz').read_bytes())
    # CASTLE2 repaints visible creatures in roster order after drawing the terrain.
    def replay(actions, probes, digest):
        game = api.request(base, '/api/2/games/load', save, 'application/octet-stream')
        route = '/api/2/games/' + game['id']
        maps = hashlib.sha256()
        for turn, action in enumerate(actions, 1):
            state = api.request(base, route + '/move', {'action': action})['state']
            assert state['clock'] == 3151 + turn * 25
            maps.update(hashlib.sha256(base64.b64decode(state['map'])).digest())
            scene = api.request(base, route + '/scene')
            if state['clock'] in probes:
                x, y, expected = probes[state['clock']]
                draws = [(op['resourceId'], op['mirrored']) for op in scene['operations']
                         if (op['x'], op['y']) == (x * 32, y * 32)]
                assert draws == expected * 2, draws
        assert maps.hexdigest() == digest
        return state

    state = replay([8] * 15 + [7], {
        3251: (14, 33, [(0x9103, False), (334, True)]),
        3276: (15, 34, [(0x9103, False), (334, False)]),
        3501: (41, 28, [(0x9102, False), (31, False), (361, True)]),
        3551: (40, 29, [(0x9102, False), (361, True)]),
    }, '0d694e2942d1b2fe2c93fa0a7a8be3fbc33dd02d32dad6fc463c63d3b7526029')
    assert (state['health'], state['deathReason']) == (-4, 'Killed by an Evil Warrior')

    state = replay([8] * 9 + [2] + [1] * 12, {
        3601: (39, 29, [(0x9102, False), (32, False), (361, True)]),
    }, '430b70db4e7584e8ec6bbf398a47f3e6f8f833cad3f1ee65e8f496acf3299c34')
    assert (state['x'], state['y'], state['health']) == (36, 26, 5)

    # The second inherited arch tile leads to a zero-sized Level 48 in CASTLE2.
    # The retained stair at (36,26) has no connection and reads Level 56.
    def check_exit(fixture, action, reason):
        road = gzip.decompress((Path(__file__).parent / 'fixtures' / f'{fixture}.sav.gz').read_bytes())
        game = api.request(base, '/api/2/games/load', road, 'application/octet-stream')
        route = '/api/2/games/' + game['id']
        if fixture == 'fresh-arch3':
            state = api.request(base, route + '/move', {'action': 5})['state']
            assert (state['level'], state['x'], state['y']) == (3, 12, 23)
        before = api.request(base, route + '/save', binary_response=True)
        try:
            api.request(base, route + '/move', {'action': action})
        except RuntimeError as error:
            assert 'HTTP 409' in str(error) and reason in str(error)
        else:
            raise AssertionError(f'Unconnected exit accepted in {fixture}')
        assert api.request(base, route + '/save', binary_response=True) == before
        return route

    check_exit('fresh-arch3', 5, 'generated-floor event or trap')
    route = check_exit('fresh-road4', 10, 'matching recorded stair and connection')
    for action in map(int, '1777777781221'):
        state = api.request(base, route + '/move', {'action': action})['state']
        api.request(base, route + '/scene')
    assert (state['x'], state['y'], state['health'], state['clock']) == (30, 20, 3, 4051)
    assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == (
        '0e60898bfc1ced1d26c7659409b7e30a7b8a51d402ef296245c046b624798d2d')
    saved = api.request(base, route + '/save', binary_response=True)
    start = int.from_bytes(saved[12:14], 'little')
    assert saved[start+60:start+64].hex() == '6fd686e3'


def check_fresh_road_goblin(base):
    save = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('fresh-road5.sav.gz').read_bytes())
    game = api.request(base, '/api/2/games/load', save, 'application/octet-stream')
    route = '/api/2/games/' + game['id']
    # Species 54 crosses terrain 97 and changes facing between the two rows.
    for action in [7] * 8 + [1] * 14 + [3, 3, 4, 3, 3, 4]:
        state = api.request(base, route + '/move', {'action': action})['state']
        scene = api.request(base, route + '/scene')
        if state['clock'] in (4701, 4751, 4801):
            mirrored = state['clock'] != 4701
            row = 24 if mirrored else 23
            draws = [(op['resourceId'], op['mirrored']) for op in scene['operations']
                     if (op['x'], op['y']) == (12 * 32, row * 32)]
            assert draws == [(0x9102, False), (29, False), (335, mirrored)] * 2, draws
    assert (state['clock'], state['health']) == (4801, -3)
    assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == (
        '0383fc8ea48763ce11c16a1fafd1ae21c3b3fc92a0ceda8c0ba4e5115e500e0f')

    # The off-screen pursuer must retain its target or the Goblin rolls diverge.
    for actions, tick, hp, message, rng, digest in [
        ([9], 4126, 3, 'You hit the Goblin in the head!',
         '103e1b05', '9fe76b6d64bcfbb61ce675861f0158c9c6cc29088e4faf7850bb2478d19264d2'),
        ([9, 9], 4176, 0, 'You missed the Goblin!\nThe Goblin hits you!',
         None, '8a2448b930bb953f72e1cc0271a40ad4477d7e1fe692de1fcb5bfa687fe847ac'),
        ([9, 5, 5, 5, 1, 1, 1], 4326, 3,
         'You crush the Goblin, splintering bone and spraying gore.\nThe Goblin is dead!',
         '1452d691', '665b7119648f88b4e2d6cfb981662f4863a0f7896429f9d83980c1d9b9a8f980'),
        ([9, 5, 5, 5] + [1] * 4, 4376, 1, 'Your swing goes wide!\nThe Goblin Fighter hits you!',
         '06d48e86', 'eaf441e66c3d98f34f5d4096b263a3258875b16d419112d377bc97c8f2827b8a'),
        ([9, 5, 5, 5] + [1] * 5, 4426, -6, 'Your swing goes wide!\nThe Goblin Fighter hits you!',
         None, 'b303664e76ea832d467f867f44d6c41bbc35e48ff75f7767ed6b14dd1ffc8f2d'),
        ([5, 5, 5, 42, 42, 1], 4301, 3, 'The Goblin laughs fiendishly at your futile attack.\nThe Goblin hits you!',
         'a2eefe48', '3724e02396318c765ce1ac0adb27381268360884fb960694da18346d936a5b62'),
        ([5, 5, 5, 1, 1], 4226, 4, 'You missed the Goblin!',
         '688aedae', '9b18ae074cb9938d9ae90ace0dcbfc2d266914090b795f0176639ab757029e57'),
        ([3] * 10 + [1] * 4, 4451, 1,
         'You slash at air as the Gray Wolf dances back.\nThe Gray Wolf bites you!\n'
         'The Pale Wraith touches you!\nYou feel stupider!\nYou resist the attack!',
         '7091be58', '3ce53fe08c8d61d33b7507e9ad45266bd46e5a52ea70d70fb48163ba5bf89c17'),
        ([7] * 8 + [1] * 10 + [3] * 6, 4676, 4, None,
         'b1266d4f', '5d53bcfbdbaadb081964a2be9f82712e8fb89accc4bfac1c5f67069f3de081f3'),
        ([7] * 8 + [1] * 10 + [3] * 7, 4726, -3,
         'The Young White Dragon laughs fiendishly at your futile attack.\n'
         'The Young White Dragon lashes you!\nThe Young White Dragon tramples you!',
         None, 'b6a8b2f5725d6946aaaca1f9d1754863ed520e51ea7603c90ef4a49511dd8399'),
        ([3] * 20 + [1] * 6, 4726, 2,
         'You missed the Giant Bat!\nThe Giant Bat bites you!\nThe Giant Bat missed you!',
         '201d86c5', 'd3809da5864c4cd41dc7c09f189d71adf7bbd0955393dc8ce4867e046525126d'),
        ([3] * 20 + [1] * 7, 4776, -3,
         'You merely bruise the Giant Bat as it dodges to one side.\nThe Wolf-Man hits you!',
         None, 'c7b11f83e1ef9419899a6480c0a3dfdc9f83dcac335bdd4464475d17be5f2bbe'),
    ]:
        game = api.request(base, '/api/2/games/load', save, 'application/octet-stream')
        route = '/api/2/games/' + game['id']
        for action in actions:
            result = api.request(base, route + '/move', {'action': action})
            api.request(base, route + '/scene')
        state = result['state']
        assert (state['clock'], state['health'], result['message']) == (tick, hp, message), result['message']
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == digest
        if hp <= 0:  # CASTLE2 death ends the playable session.
            continue
        saved = api.request(base, route + '/save', binary_response=True)
        start = int.from_bytes(saved[12:14], 'little')
        assert saved[start+60:start+64].hex() == rng


def check_helm_pursuit(base):
    # The old checkpoint isolates the Fire Elemental at (2,52). Replaying from
    # the stairs also exercises the dragon's earlier remembered-target turns.
    cases = [
        ('elemental626', 'p', 156570, (12, 47), '136ac3dd', 'e1a8ea33d07c9688b67f6e221b1603e1427d8b75e1e237a47d38039272d07c64'),
        ('stairs627', '9', 156120, (3, 25), '25761491', 'b7ec082dce06488e9a918d01cc098b5e1b4b14e551ef3e415e9e1e71b8188fe0'),
        ('return619', 'p', 158370, (42, 5), 'bd3edc53', '0092051aeb8d7bcc08538f1e8191756d779d5c719fc9af9e7f1efb06b7953001'),
        ('return603', 'p', 164045, (16, 22), 'e06a5907', 'f72430870fde4ab326b4cb4a3eb195b20d2033073e955c322708913848fedd94'),
        ('return603', '2rrp', 164170, (17, 22), 'b9e93486', 'a3f36c2d85d64517fc1ecd851819af153717ef2d8a133e7bbd4017a6bbd55097'),
        ('return603', 'r11rrrpp', 164482, (12, 9), '87d3b956', 'dc56eb69225ff2be7bd03f190576eac83cd64620034777b458c7e43cf1569e20'),
        ('return603', '2rp2hhp77', 164395, (23, 4), '72f4c86c', '220438b140b665c21f1decbb536371f9c9d00f7ef76d12005988ccc74dcad27e'),
        ('helm626', 'p' * 9, 156570, (10, 30), 'f201affd', '7e399a985f9d9ea7844c6b4dbd3b402b5c6f18e38d86bb0b2db8ccfaad92db02'),
        ('helm625', 'rpph76p', 157145, (21, 22), '42d3c593', 'e62d8b4cb8e051773ef57b10190a603b777eb1ca03f5971016049976d870eb84'),
        ('helm620', 'ppp445r333p4p9', 158945, (35, 2), '79129a06', '679b37a531756ffc816e10f9db047ba0d7471f80d75cbd433322e54fde7bd653'),
        ('helm617', 'p2ppr69', 160445, (6, 15), 'c6da5f2e', '307399e655e910f82f744c6d6a254db8595dbba3e71b8594c8e187c6e1a25845'),
        ('helm615', 'ppp', 161245, (10, 3), '713fb569', '0ca4ef4266ac4c37cf802fe7f5b1e967ebc8a0f58c2b3c3341d5f9b8567f83e7'),
        ('helm605', 'pp', 164295, (33, 14), 'e3fd685f', '61808588dffbfea2c4b8361b93523971c167c0f1dca1c9118fd0a29dba5fefef'),
        ('keep625', '3', 168770, (29, 23), '4f550171', 'eade287c552871154e83cec29fa02d9f6b01a552e92857b12a9fd739446b3d10'),
        ('approach626', '1', 171370, (12, 24), '4f550171', '538ab8332bc1bae1cccf27e1f0f2889504eb282ad9a65d642ab8333b463d8acb'),
        ('approach626', '1111812111111111111177777777737', 172120, (3, 5), 'b2bbcc44', '6f9fe04d245950f90bd18ff3ad099e83806010f119a7c7f58f2f5d87ff038f00'),
        ('helm600', '5555555555444443345555', 168620, (28, 20), '4f550171', 'eade287c552871154e83cec29fa02d9f6b01a552e92857b12a9fd739446b3d10'),
        ('helm601', '5555', 166220, (12, 4), '4f550171', 'a183673103b60f4cf60a14bb0396a7e1675980e9ce474b0efc6ddba3cfb7f5ec'),
        ('helm601', '5333333553333333333333333555555555555555553333333555555355555353333333355555', 168020, (51, 37), '4f550171', 'a183673103b60f4cf60a14bb0396a7e1675980e9ce474b0efc6ddba3cfb7f5ec'),
        ('helm602', '5333555', 165970, (12, 18), '4f550171', '58ed9c60749d8be8a8b1e160b50e3d6680d2945f15d804b78a8ef5543219349f'),
        ('helm603', 'p', 164820, (21, 24), 'a2fd77ed', '472d7416375a172ca9e88bca3a4a4422b3936cb6a13c927ce6cbfdaad7b9044c'),
        ('helm603', 'r11rrrpp88', 165220, (23, 9), 'dd5bccc1', '221b9c7fa902b5343171ac1e2e7701af7798404e229dd6eddccd288753481b72'),
        ('helm603', 'r11rrrpp8prrrpp7', 165520, (27, 4), '34197e2d', 'ee23ce97d1660f6a6867a6cc79fa19cfa68a047c4d30457e52b3e8e8dd88fa39'),
        ('helm603', 'r11rrrpp8prrrpp77', 165570, (27, 4), 'f37b86a4', 'c90eb44c51e23705c85f02876cc5ff1d04e2d48e7dfb1b550b836217239715c1'),
        ('helm603', 'r11rrrpp8', 165170, (23, 9), '74de764f', 'de0185fdce7fc8f37b2e1e78dc02ce8a80840f11617e9a247177384024d8f311'),
        ('helm603', 'r11rrrpprrrphrrprphpp', 165795, (31, 17), '56e7addc', 'c55f4bfc80c2e7ed98a8024b4f509340866ac0397efdb5466a4369a2fc6e7df4'),
        ('helm603', '1rhpp', 164995, (10, 2), '328ac69d', '0dda49366aa498ef271f843c9ca98679486e8d04470094ba7e612ea6f03639c6'),
        ('helm603', 'r2rp', 164945, (22, 12), 'c8906784', 'da4ff475427dd262b41b391e54991e901e8d76d2c074d8b25e3e48365dfe3f5e'),
        ('helm603', 'r11rrrppp', 165195, (19, 13), 'dd5bccc1', '0621cbd7c28f64a64300afef2cd0ae05bbd7419db1b4ed633649054fc156b3bd'),
    ]
    for fixture, sequence, clock, position, rng, digest in cases:
        save = gzip.decompress(Path(__file__).with_name('fixtures').joinpath(f'shade-{fixture}.sav.gz').read_bytes())
        game = api.request(base, '/api/2/games/load', save, 'application/octet-stream')
        route = '/api/2/games/' + game['id']
        for action in sequence:
            if action.isdigit():
                state = api.request(base, route + '/move', {'action': int(action)})['state']
                if fixture == 'approach626':
                    if state['clock'] == 172120:
                        assert state['story']['page'] == 26 and 'The Helm is thine to keep' in state['story']['text']
                        api.request(base, route + '/story/advance', {})
                    else:
                        assert not state.get('story'), state.get('story')
                if fixture in ('helm602', 'approach626'):
                    api.request(base, route + '/scene')
                continue
            index = {'p': 4, 'r': 21, 'h': 0}[action]
            state = api.request(base, route + '/spells/cast', {'index': index, 'continueOverdraw': False})['state']
        assert (state['x'], state['y']) == position and state['clock'] == clock
        assert [item['name'] for item in state['bag']].count('Helm of Storms') == 1
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == digest
        save = api.request(base, route + '/save', binary_response=True)
        start = int.from_bytes(save[12:14], 'little')
        assert save[start+60:start+64].hex() == rng
        if sequence == '2rp2hhp77':
            assert state['health'] == 20 and bytes.fromhex('0a612a002a00323200008701000044820200') in save
            hit = api.request(base, route + '/move', {'action': 7})
            end = hit['state']
            assert (end['clock'], end['health'], end['deathReason']) == (164445, 0, 'Killed by a Manticore')
            assert hit['message'] == ('You hit the Manticore!\n'
                                      'The Manticore attacks you 6 times and tailspikes hit you 5 times!'), hit['message']
            assert hashlib.sha256(base64.b64decode(end['map'])).hexdigest() == (
                '9b5915f8133a2c88466f7701ceebeaab20e20890561f5a0ae85f6ef7d0a81f27')

            # Replay the alternate Sleep branch from the same pre-attack save.
            game = api.request(base, '/api/2/games/load', save, 'application/octet-stream')
            route = '/api/2/games/' + game['id']
            api.request(base, route + '/spells/cast', {'index': 23, 'continueOverdraw': False})
            asleep = api.request(base, route + '/spells/target', {'x': 22, 'y': 4})
            assert asleep['state']['health'] == 16
            for tick, hp, message, digest in [
                (164495, 11, 'You missed the Manticore!\nThe White Wolf bites you!',
                 'd421ae1e6af149c430570be337588840eb1b0a52779408a49e80137d243e6d1a'),
                (164545, 1, 'The Manticore evades your attack!\nThe White Wolf freezes you!',
                 'cdaf63c41f7d8ec66186c46d7d90b31148662a822be14785ab2a9074fbc075ca'),
                (164595, 0, 'You hit the Manticore!\nThe Manticore attacks you 6 times and tailspikes hit you 1 time!',
                 '3cda488b7dbab51ee7c1edd51ed3ec20f6253bed2b037dea6515150b783a11a0'),
            ]:
                hit = api.request(base, route + '/move', {'action': 7})
                end = hit['state']
                assert (end['clock'], end['health'], hit['message']) == (tick, hp, message), hit['message']
                assert hashlib.sha256(base64.b64decode(end['map'])).hexdigest() == digest
            assert end['deathReason'] == 'Killed by a Manticore'
        if fixture == 'return603' and sequence == 'r11rrrpp':
            scene = api.request(base, route + '/scene')
            actor = [op for op in scene['operations'] if (op['x'], op['y']) == (12 * 32, 19 * 32)]
            assert [(op['resourceId'], op['mirrored']) for op in actor] == [(0x9103, False), (311, True)] * 2, actor
        if fixture == 'return603' and sequence == '2rrp':
            scene = api.request(base, route + '/scene')
            draws = [op['resourceId'] for op in scene['operations'] if (op['x'], op['y']) == (31 * 32, 19 * 32)]
            assert draws == [0x9000, 5], draws
        if fixture == 'return603' and sequence == 'p':
            scene = api.request(base, route + '/scene')
            draws = [op['resourceId'] for op in scene['operations'] if (op['x'], op['y']) == (21 * 32, 4 * 32)]
            assert draws == [0x9201, 22], draws
            actor = [op for op in scene["operations"] if (op["x"], op["y"]) == (17 * 32, 22 * 32)]
            assert [(op["resourceId"], op["mirrored"]) for op in actor] == [(0x9200, False), (380, True)] * 2
            assert any((op["x"], op["y"], op["resourceId"]) == (35 * 32, 18 * 32, 0x9001)
                       for op in scene["operations"])
        if sequence in ('r11rrrpp8prrrpp7', 'r11rrrpp8prrrpp77'):
            assert bytes.fromhex('010c03000a002832') in save  # 3 of 10 HP after the hit and subsequent miss
        if sequence == 'r11rrrpp8':
            # The bat at (21,4) keeps its target and deadline four ticks ahead.
            assert bytes.fromhex('0a60050005004b3200000f01000036850200010001010415ff16') in save


def check_level27_fire_escape(base):
    save = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-fire627.sav.gz').read_bytes())
    game = api.request(base, '/api/2/games/load', save, 'application/octet-stream')
    route = '/api/2/games/' + game['id']
    # CASTLE2 moves species 16 from (50,25) to (49,24) after the fourth Phase Door.
    for index in [21] * 12 + [4] * 4:
        state = api.request(base, route + '/spells/cast', {'index': index, 'continueOverdraw': False})['state']
    assert (state['x'], state['y'], state['clock']) == (56, 43, 146970)
    assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == '205e8f745ecd1f4978dd4da94a1b72ece2e1da87e9c458fa2a10b010d9cbf395'
    save = api.request(base, route + '/save', binary_response=True)
    start = int.from_bytes(save[12:14], 'little')
    assert save[start+60:start+64].hex() == 'f1e7172d'


def check_level27_phase_pursuit(base):
    save = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-blue527.sav.gz').read_bytes())
    game = api.request(base, '/api/2/games/load', save, 'application/octet-stream')
    route = '/api/2/games/' + game['id']
    # CASTLE2 moves species 4 north from (29,50) after its target row clears.
    for _ in range(3):
        state = api.request(base, route + '/spells/cast', {'index': 4, 'continueOverdraw': False})['state']
    assert (state['x'], state['y'], state['clock']) == (32, 40, 136920)
    assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == '1c6c8ea8dac7c8e4dde573177ed8e7e398039c4bf6b4f3959a190465dd6d0359'
    save = api.request(base, route + '/save', binary_response=True)
    start = int.from_bytes(save[12:14], 'little')
    assert save[start+60:start+64].hex() == 'd02b275d'


def check_level27_blue_dragon(base):
    save = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-green527.sav.gz').read_bytes())
    game = api.request(base, '/api/2/games/load', save, 'application/octet-stream')
    route = '/api/2/games/' + game['id']
    for _ in range(8):
        turn = api.request(base, route + '/move', {'action': 3})
    state = turn['state']
    assert turn['message'].splitlines() == [
        'You missed the Very Old Blue Dragon!',
        'The Very Old Blue Dragon lashes you!',
        'The Very Old Blue Dragon tramples you!',
    ] + ['You feel less resistant to Acid!'] * 2, turn['message']
    assert (state['health'], state['mana'], state['clock']) == (17, 20, 135620)
    assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == 'a0a994522155703c9073c9d08e704b65fafc6d65c64e695f9ebf6ac1f5d56037'
    save = api.request(base, route + '/save', binary_response=True)
    start = int.from_bytes(save[12:14], 'little')
    assert save[start+60:start+64].hex() == '03ea8ab1'


def check_level27_slowing_glyph(base):
    save = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-gas527.sav.gz').read_bytes())
    game = api.request(base, '/api/2/games/load', save, 'application/octet-stream')
    route = '/api/2/games/' + game['id']
    # CASTLE2 pursues the remembered column after the secret door breaks.
    for step, action in enumerate([42] * 3 + [7] * 11 + [8] + [7] * 6, 1):
        turn = api.request(base, route + '/move', {'action': action})
        if step in (3, 6):
            scene = api.request(base, route + '/scene')
            draws = [op['resourceId'] for op in scene['operations'] if (op['x'], op['y']) == (49 * 32, 57 * 32)]
            dragon = 335 if step == 3 else 322
            assert draws == [37376, 28, dragon] * 2, draws
    assert turn['message'].splitlines() == ['You trigger a hidden glyph!', 'You feel slower']
    state = turn['state']
    assert (state['x'], state['y'], state['clock']) == (30, 56, 133632)
    assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == 'e44b996a139d368f9fd2514c219b2a591b5394e22370a879fdd5a35c14396c26'
    save = api.request(base, route + '/save', binary_response=True)
    start = int.from_bytes(save[12:14], 'little')
    assert save[start+60:start+64].hex() == '5163cd08'


def check_level27_slowing_gas(base):
    save = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-earth527.sav.gz').read_bytes())
    # CASTLE2 04:04a4. Re-entering the revealed trap stacks the movement penalty.
    for action, tick, rng, digest in (
        (3, 129757, 'dba0dba5', '5f0944c25b5a28fd9a393589f89ea6a696c3a272382632836104545b40ce9efc'),
        (7, 129794, '5e96e606', '33c9bdeeca64f2add6bd6e8377921744f016d6b708505a34de0e6dfc54745718'),
        (3, 129844, 'ef9b5cae', 'cdaa4cbbbbef72f77d44467112f1599181daa1f9f69bff3fe842af53a5cdfa62'),
        (3, 129894, 'cfee6405', 'd117e7f5b2fe9f20ba662960da58ca6544fee864164f3b2259aa2f948a2200ba'),
    ):
        game = api.request(base, '/api/2/games/load', save, 'application/octet-stream')
        route = '/api/2/games/' + game['id']
        turn = api.request(base, route + '/move', {'action': action})
        state = turn['state']
        assert state['clock'] == tick
        if state['x'] == 45:
            assert turn['message'].splitlines() == ['A cloud of gas surrounds you!', 'You feel slower']
        else:
            assert not turn['message']
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == digest
        save = api.request(base, route + '/save', binary_response=True)
        start = int.from_bytes(save[12:14], 'little')
        assert save[start+60:start+64].hex() == rng


def check_surtur_double_gate(base):
    save = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-lure527.sav.gz').read_bytes())
    game = api.request(base, '/api/2/games/load', save, 'application/octet-stream')
    route = '/api/2/games/' + game['id']
    api.request(base, route + '/spells/cast', {'index': 3, 'continueOverdraw': False})
    result = api.request(base, route + '/spells/target', {'x': 19, 'y': 15})
    assert result['messages'] == ['The Magic Arrow hit Surtur!'] + ['Surtur opens a gate!'] * 2
    state = api.request(base, route + '/story/advance', {})
    assert (state['clock'], state['health'], state['mana']) == (126545, 35, 7)
    assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == '2408f6f1d3d332b3fd89e3088f775c34ef7714b6d30a8e72e34142452c82cde4'
    stream = api.request(base, route + '/save', binary_response=True)
    start = int.from_bytes(stream[12:14], 'little')
    assert stream[start+60:start+64].hex() == '2120a6b3'


def check_surtur_whirlwind(base):
    save = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-cross527.sav.gz').read_bytes())
    game = api.request(base, '/api/2/games/load', save, 'application/octet-stream')
    route = '/api/2/games/' + game['id']
    for _ in range(2):
        api.request(base, route + '/spells/cast', {'index': 4, 'continueOverdraw': False})
    for action in (8, 2):
        turn = api.request(base, route + '/move', {'action': action})
    assert turn['message'] == 'Surtur summons a whirlwind around you!'
    # CASTLE2 moves species 119 from (25,6) to (24,7) after clearing only its target row.
    api.request(base, route + '/spells/cast', {'index': 23, 'continueOverdraw': False})
    result = api.request(base, route + '/spells/target', {'x': 15, 'y': 6})
    assert result['messages'] == ['The Abyss Fiend is immune to the attack!']
    state = result['state']
    assert (state['clock'], state['health'], state['mana']) == (126245, 9, 8)
    assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == 'ef39c1ea7b3927f9a6e112415ce09ee3b302b69ac10bf9f4aeb062ef5f737d21'
    stream = api.request(base, route + '/save', binary_response=True)
    start = int.from_bytes(stream[12:14], 'little')
    assert stream[start+60:start+64].hex() == '9bf8507b'

    api.request(base, route + '/spells/cast', {'index': 3, 'continueOverdraw': False})
    result = api.request(base, route + '/spells/target', {'x': 15, 'y': 6})
    assert result['messages'] == ['The Magic Arrow hit Surtur!', 'Surtur opens a gate!',
                                  'The Fire Elemental burns you!'] + ['The Abyss Fiend hits you!'] * 2
    state = result['state']
    assert (state['clock'], state['health'], state['mana']) == (126295, -12, 7)
    assert state['deathReason'] == 'Killed by an Abyss Fiend'
    # With the direct approaches occupied, the first Fiend sidesteps to (17,8).
    tiles = base64.b64decode(state['map'])
    assert tiles[(8 * 64 + 17) * 3 + 2] == 57
    assert hashlib.sha256(tiles).hexdigest() == 'f53fc27e7bb74056c3f23574030ce28b86bd57282a4be29258f0e7466b94b4b5'


def check_five_mana_sleep(base):
    save = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-shield526.sav.gz').read_bytes())
    game = api.request(base, '/api/2/games/load', save, 'application/octet-stream')
    route = '/api/2/games/' + game['id']
    for index in [21] * 9 + [4] * 5:
        state = api.request(base, route + '/spells/cast', {'index': index, 'continueOverdraw': False})['state']
    sleep = next(spell for spell in state['spells'] if spell['index'] == 23)
    assert sleep['manaCost'] == 5 and sleep['canCast'], sleep
    assert (state['x'], state['y'], state['mana']) == (52, 9, 24)
    api.request(base, route + '/spells/cast', {'index': 23, 'continueOverdraw': False})
    result = api.request(base, route + '/spells/target', {'x': 52, 'y': 8})
    state = result['state']
    assert 'You see the Bear-Man fall asleep!' in result['messages'], result['messages']
    assert (state['clock'], state['mana'], state['health']) == (125720, 19, 35)
    assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == '63371a0f8eb6a9a503a4ad130645bf93e7ffd148c20a57a7cf70228035c58df2'
    stream = api.request(base, route + '/save', binary_response=True)
    start = int.from_bytes(stream[12:14], 'little')
    assert stream[start+60:start+64].hex() == 'ae5f4ca4'


def check_white_wolf_scrolls(base):
    save = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-back25.sav.gz').read_bytes())
    def approach(steps):
        game = api.request(base, '/api/2/games/load', save, 'application/octet-stream')
        route = '/api/2/games/' + game['id']
        for action in ([5, 1] * 7)[:steps]:
            api.request(base, route + '/move', {'action': action})
        for spell in (21, 21, 21, 21, 4):
            turn = api.request(base, route + '/spells/cast', {'index': spell, 'continueOverdraw': False})
        return route, turn['state']

    route, state = approach(13)
    for slot, x, y in ((1, 13, 14), (0, 12, 12)):
        api.request(base, route + '/items/use', {'handle': state['bag'][slot]['handle']})
        state = api.request(base, route + '/spells/target', {'x': x, 'y': y})['state']
    assert state['health'] == 2
    adjacent = api.request(base, route + '/save', binary_response=True)
    result = api.request(base, route + '/move', {'action': 5})
    assert result['message'].splitlines() == ['You missed the White Wolf!', 'The White Wolf freezes you!']
    state = result['state']
    assert (state['clock'], state['health'], state['deathReason']) == (95529, -5, 'Killed by a White Wolf')
    assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == '8a79e418786562daec05bc4d6368b6713f84b3141186e6fcdc48e437cf190a09'

    game = api.request(base, '/api/2/games/load', adjacent, 'application/octet-stream')
    route = '/api/2/games/' + game['id']
    api.request(base, route + '/spells/cast', {'index': 23, 'continueOverdraw': False})
    api.request(base, route + '/spells/target', {'x': 12, 'y': 11})
    sleeping = api.request(base, route + '/save', binary_response=True)
    for step, message in enumerate((
        'Your swing goes wide!',
        'The White Wolf evades your clumsy blow!',
        'You missed the White Wolf!',
        'You slash at air as the White Wolf dances back.',
        'You hit the White Wolf on the flank!\nThe White Wolf freezes you!',
    ), 1):
        result = api.request(base, route + '/move', {'action': 5})
        assert result['message'] == message, result['message']
        state = result['state']
        assert (state['clock'], state['health']) == (95529 + 50 * step, 2 if step < 5 else -1)
        if step == 4:
            pending = api.request(base, route + '/save', binary_response=True)
            wolf = pending.rindex(bytes.fromhex('0a63080020003232000086'))
            assert pending[wolf + 11] in (2, 3) and pending[wolf + 26] == 0xd8
            game = api.request(base, '/api/2/games/load', pending, 'application/octet-stream')
            route = '/api/2/games/' + game['id']
    assert state['deathReason'] == 'Killed by a White Wolf'
    assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == '6cd8e16444b39112d6541d92103a7718f2ad0cc32e4b447ce4ef780551c2ef2b'

    game = api.request(base, '/api/2/games/load', sleeping, 'application/octet-stream')
    route = '/api/2/games/' + game['id']
    for action in (1, 5) * 3 + (5, 5):
        result = api.request(base, route + '/move', {'action': action})
    assert result['message'].splitlines() == ["You crush the White Wolf's spine into useless pulp.", 'Welcome to Level 3']
    assert result['state']['levelUpChoices']
    learned = api.request(base, route + '/spells/learn', {'index': 3})
    assert learned['messages'] == ['You learn the spell of Magic Arrow', 'The White Wolf is dead!']
    state = learned['state']
    assert (state['clock'], state['health'], state['mana'], state['experience']) == (95779, 10, 13, 55)
    assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == '0d7ac91d45ba12eff3f13faf58be0d6f57b7393cbcfdd0d8416118c76dfdb998'
    stream = api.request(base, route + '/save', binary_response=True)
    start = int.from_bytes(stream[12:14], 'little')
    assert stream[start+60:start+64].hex() == 'de6a8e8b'
    restored = api.request(base, '/api/2/games/load', stream, 'application/octet-stream')
    assert restored['state']['experience'] == 55 and restored['state']['spells'] == state['spells']
    scene = api.request(base, '/api/2/games/' + restored['id'] + '/scene')
    assert scene['scene']['cells'][8 * 64 + 12]['terrain'] == 33
    assert [op['resourceId'] for op in scene['operations'] if (op['x'], op['y']) == (384, 256)] == [37376, 11]

    route, _ = approach(2)
    api.request(base, route + '/spells/cast', {'index': 23, 'continueOverdraw': False})
    target = {'x': 12, 'y': 13}
    sleep = api.request(base, route + '/spells/target', target)
    assert sleep['messages'] == ['You see the White Wolf fall asleep!']
    asleep = api.request(base, route + '/save', binary_response=True)
    wolf = asleep.rindex(bytes.fromhex('0a6320002000323200000e'))
    flags = asleep[wolf + 11]
    assert flags in (2, 3)
    for slot, spell, hp in ((0, 'Cold Bolt', 24), (1, 'Cold Ball', 16)):
        game = api.request(base, '/api/2/games/load', asleep, 'application/octet-stream')
        route = '/api/2/games/' + game['id']
        scroll = game['state']['bag'][slot]
        assert scroll['canUse'], spell
        api.request(base, route + '/items/use', {'handle': scroll['handle']})
        result = api.request(base, route + '/spells/target', target)
        assert result['messages'] == [f'The {spell} hit the White Wolf!', 'The White Wolf bites you!']
        state = result['state']
        assert (state['clock'], state['health'], state['mana'], len(state['bag'])) == (95154, 3, 0, 2)
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == '514e6c3be63fba462899f9c60c48aa8168b693c03af01822646efd6635449360'
        stream = api.request(base, route + '/save', binary_response=True)
        start = int.from_bytes(stream[12:14], 'little')
        assert stream[start+60:start+64].hex() == '393e6a54'
        assert bytes([10, 99, hp, 0, 32, 0, 50, 50, 0, 0, 0x87, flags]) in stream


def check_cold_ball_passage(base, save, turns):
    # CASTLE2 10:1538 slot 16. The first scroll is Cold Bolt and remains in the bag.
    for direct in (False, True):
        game = api.request(base, '/api/2/games/load', save, 'application/octet-stream')
        route = '/api/2/games/' + game['id']
        bolt, ball = api.request(base, route + '/items/get', {})['state']['bag']
        assert ball['canUse']
        if direct:
            for turn in turns:
                api.request(base, route + '/move', {'action': turn['action']})
        pending = api.request(base, route + '/items/use', {'handle': ball['handle']})
        assert pending['state']['targeting'] == 'cold-ball'
        x, y = (7, 11) if direct else (16, 12)
        result = api.request(base, route + '/spells/target', {'x': x, 'y': y})
        state = result['state']
        if direct:
            assert result['messages'] == ['The Cold Ball hit the Abyss Fiend!', 'The Abyss Fiend resists the attack!',
                                          'The Abyss Fiend hits you!', 'The Abyss Fiend hits you!'], result['messages']
            expected = (87179, 6, '6a926fa8', '715be6511e045cd3886fdb9005d1fb0743c04784d0f4a7d9c58ffe3367229adb')
        else:
            assert result['messages'] == ['The Cold Ball expodes in midair!']
            expected = (86854, 18, '1abb8170', '71fcf743ec516540e3e507d73196b1bb9d191d411814c631b978dd2d3c256aa8')
        stream = api.request(base, route + '/save', binary_response=True)
        start = int.from_bytes(stream[12:14], 'little')
        assert (state['clock'], state['health'], stream[start+60:start+64].hex(),
                hashlib.sha256(base64.b64decode(state['map'])).hexdigest()) == expected
        assert state['mana'] == 0 and [item['handle'] for item in state['bag']] == [bolt['handle']]


def check_cold_bolt_scroll(base):
    # CASTLE2 10:1538 queues 150 ticks under slowing gas, 04:04a4 scales again.
    save = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-ridge27.sav.gz').read_bytes())
    game = api.request(base, '/api/2/games/load', save, 'application/octet-stream')
    route = '/api/2/games/' + game['id']
    scroll, = api.request(base, route + '/items/get', {})['state']['bag']
    assert scroll['canUse']
    pending = api.request(base, route + '/items/use', {'handle': scroll['handle']})
    assert pending['state']['targeting'] == 'cold-bolt' and not pending['state']['bag']
    assert pending['messages'] == ['Command Pending: Magic Spell...']
    result = api.request(base, route + '/spells/target', {'x': 20, 'y': 33})
    assert result['messages'] == ['The Cold Bolt expodes in midair!']
    stream = api.request(base, route + '/save', binary_response=True)
    start = int.from_bytes(stream[12:14], 'little')
    assert stream[start+60:start+64].hex() == '1dcfd2e4'
    state = api.request(base, '/api/2/games/load', stream, 'application/octet-stream')['state']
    assert not state['bag'] and (state['clock'], state['mana'], state['health']) == (76154, 0, 18)
    assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == 'c7b3c4944fc90e0e93a7557f45d9e8d56020af9de8a80d5093bc3ecb0c572430'

    # After the three disarms, slowing gas has expired and the same scroll takes 100 ticks.
    trained = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-train27.sav.gz').read_bytes())
    game = api.request(base, '/api/2/games/load', trained, 'application/octet-stream')
    route = '/api/2/games/' + game['id']
    scroll, = game['state']['bag']
    assert game['state']['experience'] == 24 and scroll['canUse']
    api.request(base, route + '/items/use', {'handle': scroll['handle']})
    result = api.request(base, route + '/spells/target', {'x': 20, 'y': 28})
    assert result['messages'] == ['The Cold Bolt expodes in midair!']
    assert result['state']['clock'] == 86404 and not result['state']['bag']
    assert hashlib.sha256(base64.b64decode(result['state']['map'])).hexdigest() == '546e7303be0f9de0e1728ee772f14ed28389fa58ccb74801f6f60528374a2a1c'
    stream = api.request(base, route + '/save', binary_response=True)
    start = int.from_bytes(stream[12:14], 'little')
    assert stream[start+60:start+64].hex() == '5ff7b195'

    # Carry the same pickup to Surtur without spending the scroll on the way.
    game = api.request(base, '/api/2/games/load', save, 'application/octet-stream')
    route = '/api/2/games/' + game['id']
    scroll, = api.request(base, route + '/items/get', {})['state']['bag']
    for action in [1] * 11 + [3, 7] * 17 + [3] * 4 + [1] * 4:
        api.request(base, route + '/move', {'action': action})
    api.request(base, route + '/spells/cast', {'index': 4, 'continueOverdraw': True})
    for action in (1, 2):
        api.request(base, route + '/move', {'action': action})
    api.request(base, route + '/items/use', {'handle': scroll['handle']})
    result = api.request(base, route + '/spells/target', {'x': 15, 'y': 6})
    assert result['messages'] == ['The Cold Bolt hit Surtur!', 'Surtur resists the attack!',
                                  'Surtur opens a gate!'] + ['Surtur hits you!'] * 5
    state = result['state']
    assert (state['clock'], state['mana'], state['health']) == (78264, -1, -61)
    assert state['deathReason'] == 'Killed by The Demon Lord Surtur'
    assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == 'edc25d6b5d2ddca3e29f02c74d5052e707eb1881ff03702c199822abb869aa32'


def check_fireball_scroll(base, save, turns):
    # CASTLE2 10:1538 slot 15, then 04:04a4 on the dragon or a nearby tile.
    game = api.request(base, '/api/2/games/load', save, 'application/octet-stream')
    route = '/api/2/games/' + game['id']
    scroll, = api.request(base, route + '/items/get', {})['state']['bag']
    assert scroll['canUse']
    armed = api.request(base, route + '/save', binary_response=True)
    for distance, target, hp, digest in [
        (0, 24, -40, '534eb413b3c110b320584c02b1c2a4bc6c3339c115e79c92c580f71b3a47cd94'),
        (6, 21, -17, 'b6412887a79f12f13a26458212e7e168208cb51a4daa62280ecac0c16776b199'),
    ]:
        game = api.request(base, '/api/2/games/load', armed, 'application/octet-stream')
        route = '/api/2/games/' + game['id']
        for turn in turns[:distance]:
            api.request(base, route + '/move', {'action': turn['action']})
        pending = api.request(base, route + '/items/use', {'handle': game['state']['bag'][0]['handle']})
        assert pending['state']['targeting'] == 'fireball' and not pending['state']['bag']
        assert pending['messages'] == ['Command Pending: Magic Spell...']
        result = api.request(base, route + '/spells/target', {'x': target, 'y': target})
        state = result['state']
        lines = ['The Fireball hit the Very Old Blue Dragon!', 'You were hit by a Fireball!',
                 'The Very Old Blue Dragon lashes you!', 'The Very Old Blue Dragon tramples you!']
        if distance:
            lines.insert(0, 'The Fireball expodes in midair!')
        else:
            lines.extend(['The Very Old Blue Dragon bites you!',
                          'The Very Old Blue Dragon attacks you 2 times and claws you 1 time!'])
        assert result['messages'] == lines and state['deathReason'] == 'Killed by a Very Old Blue Dragon'
        assert (state['health'], state['mana'], state['clock']) == (hp, 4, 58894 + distance * 25)
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == digest


def check_return_rune(base, route):
    # CASTLE2 10:1538 slot 15, then 04:04a4 Search or north and south.
    scroll, = api.request(base, route + '/items/get', {})['state']['bag']
    assert scroll['canUse']
    use = api.request(base, route + '/items/use', {'handle': scroll['handle']})
    assert use['messages'] == ['You feel the air charge around you...']
    assert not use['state']['bag'] and use['state']['clock'] == 62369
    assert hashlib.sha256(base64.b64decode(use['state']['map'])).hexdigest() == '3b17b1f060764c2b54739f29d338f5de71de709f2f0c98608b3dc2b6edb937d0'
    charged = api.request(base, route + '/save', binary_response=True)
    start = int.from_bytes(charged[12:14], 'little')
    assert charged[start+60:start+64].hex() == 'deca89e7'
    for actions, clock, rng in [([42], 62619, '568bc948'), ([1, 5], 62419, '0c26d9d2')]:
        game = api.request(base, '/api/2/games/load', charged, 'application/octet-stream')
        route = '/api/2/games/' + game['id']
        for action in actions:
            result = api.request(base, route + '/move', {'action': action})
        lines = ["You feel yourself yanked in a direction you didn't know existed!"]
        if action == 42:
            lines.append('You are interrupted!')
        assert result['message'].splitlines() == lines
        saved = api.request(base, route + '/save', binary_response=True)
        start = int.from_bytes(saved[12:14], 'little')
        assert saved[start+60:start+64].hex() == rng
        state = api.request(base, '/api/2/games/load', saved, 'application/octet-stream')['state']
        assert (state['level'], state['x'], state['y'], state['clock'], state['health'], state['mana']) == (2, 12, 24, clock, 11, 4)
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == '0ebbf6b8fb0c0c389fcb5bd21b2b1c235e013c886f58fb340ac87eb34d90ef66'


def check_level_eleven_melee(base):
    # CASTLE2 04:04a4 from the landing, the dart trap and the north corridor.
    save = gzip.decompress((Path(__file__).parent / 'fixtures/shade-landing11.sav.gz').read_bytes())
    glob_hit = 'The Gelatinous Glob hits you!'
    stair_attack = (['The Smirking Sneak Thief hits you!', 'You are interrupted!'],
                    23426, 0, 'Smirking Sneak Thief', 'ee2926f99867165fdbb0bb4448ec0de08ab54d19689cdfb708a332e7acef7dee')
    for actions, messages, tick, health, killer, digest in [
        ([42], *stair_attack),
        ([59], *stair_attack),
        ([5, 42], [glob_hit, 'You are interrupted!'],
         23463, -2, 'Gelatinous Glob', '93878aa841bcaad1285ee66f2b67790f24fbf8706a029106e9e91f9aae6fb9c3'),
        ([9], ['The Smirking Sneak Thief flinches as you score a hit.', glob_hit],
         23451, -3, 'Gelatinous Glob', 'bd036e0ba6d036a86b0f8e6ddfcdcffb141fc47278fbddbb4d7cff94904c223f'),
        ([5, 5], ['You miss the Gelatinous Glob by a league!', 'The Gelatinous Glob paralyzes you!',
                  "You can't move!", 'You feel a tug on your purse', glob_hit,
                  'The Gelatinous Glob missed you!'] + [glob_hit] * 7,
         24088, -32, 'Gelatinous Glob', '15884c78bad177eacd01ad8463b2a5f763546db72bb339a567e761a3ed67b6d8'),
        ([1] * 14 + [5, 5], ['The Smirking Sneak Thief cringes from your strike behind its shield.']
         + ['The Smirking Sneak Thief hits you!'] * 3,
         24044, -7, 'Smirking Sneak Thief', '8c89bb8204b31327951a66828209b626afec731d15632d6652eb8699050d89db'),
    ]:
        game = api.request(base, '/api/2/games/load', save, 'application/octet-stream')
        move = '/api/2/games/' + game['id'] + '/move'
        for action in actions:
            result = api.request(base, move, {'action': action})
        state = result['state']
        assert result['message'].splitlines() == messages
        assert (state['clock'], state['health'], state['deathReason']) == (tick, health, 'Killed by a ' + killer)
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == digest


def check_level_ten_thief(base):
    # CASTLE2 04:04a4, south instead of southeast at the stairs.
    save = gzip.decompress((Path(__file__).parent / 'fixtures/shade-pass10.sav.gz').read_bytes())
    game = api.request(base, '/api/2/games/load', save, 'application/octet-stream')
    result = api.request(base, '/api/2/games/' + game['id'] + '/move', {'action': 5})
    state = result['state']
    assert result['message'].splitlines() == [
        'You missed the Smirking Sneak Thief!', 'You feel a tug on your purse',
        'The Dust Elemental buffets you!', 'The Dust Elemental buffets you!']
    assert (state['x'], state['y'], state['clock'], state['health']) == (42, 1, 23377, -19)
    assert state['deathReason'] == 'Killed by a Dust Elemental'
    assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == (
        '90102c912c7032be9c3f4a11a3bfcdf9f30ffe8a49865810b458c95d4bda9b5d')


def check_level_nine_melee(base):
    # CASTLE2 04:04a4, three attacks from the armed checkpoint.
    fixtures = Path(__file__).parent / 'fixtures'
    save = gzip.decompress((fixtures / 'shade-armed9.sav.gz').read_bytes())
    turns = json.loads(gzip.decompress((fixtures / 'shade-pass9.json.gz').read_bytes()))
    dragon = 'The Young Adult Green Dragon '
    lashes = dragon + 'lashes you!'
    tramples = dragon + 'tramples you!'
    bites = dragon + 'bites you!'
    claws = dragon + 'attacks you 2 times and claws you 1 time!'
    for searches, end, action, position, messages, health, digest in [
        (5, 35, 2, (35, 13, 22597, 10),
         ["You crush the Hobgoblin's spine into useless pulp.", "The Hobgoblin is dead!"], 10,
         '0d30b539bb093513624b6f0f8ec628355b0a9c1a50ce0aa9dd50cadcd4e80555'),
        (9, 43, 7, (40, 5, 26493, 9),
         [dragon + 'evades your swing!', lashes, tramples, bites, claws], -19,
         '9e7aef8a8b048ea127c739609aa269c43d978a12d10f866f7d2e9509f35b5b6d'),
        (12, 37, 2, (36, 12, 29009, 1),
         ["Your blow bounces off the Young Adult Green Dragon's hide!", bites, claws, lashes, tramples], -16,
         'cae67a36f039b2d6055893b61884f0f1b67487aac1a978ae90efcfd6664ba710'),
    ]:
        game = api.request(base, '/api/2/games/load', save, 'application/octet-stream')
        move = '/api/2/games/' + game['id'] + '/move'
        for step in [42] * searches + [turn['action'] for turn in turns[7:end]]:
            state = api.request(base, move, {'action': step})['state']
        assert (state['x'], state['y'], state['clock'], state['health']) == position
        result = api.request(base, move, {'action': action})
        state = result['state']
        assert result['message'].splitlines() == messages
        x, y, tick, _ = position
        assert (state['x'], state['y'], state['clock'], state['health']) == (x, y, tick + 75, health)
        assert state.get('deathReason') == ('Killed by a Young Adult Green Dragon' if health <= 0 else None)
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == digest


def check_dungeon_resistances(base):
    # Controlled copy only. CASTLE2 segment 19:0000 learns these two spells at cost 3.
    data = bytearray(gzip.decompress((Path(__file__).parent / 'fixtures/shade-marble1245.sav.gz').read_bytes()))
    for index in (19, 20):
        offset = 430 + 12 * index + 4
        assert data[offset] == 255
        data[offset] = 3
    for index, tick, mana, rng, counters, digest in [
        (19, 135459, 10, '698c53e2', '0000010000002e000000',
         'ab7832046ad8c8856920bdf4171ca5d4c260ee72f74a205b38fc11ead3fd94b8'),
        (20, 135509, 7, '54c2a1c9', '0000010001002e000000',
         '27f06de1661bfc8ecc050de161ebc27645864f2c9fab30b2edecd4ffe0da2c78'),
        (42, 136109, 7, 'a6e8dd5b', '0000010001002e000000',
         'e3bd3878aa2fa97d9e3cc147185b7ce3e7eb6e8ec9a2e31dd9e3d1badbeb8c12'),
    ]:
        game = api.request(base, '/api/2/games/load', bytes(data), 'application/octet-stream')
        path = '/api/2/games/' + game['id']
        if index == 42:
            state = api.request(base, path + '/move', {'action': 42})['state']
        else:
            spell = next(s for s in game['state']['spells'] if s['index'] == index)
            assert spell['canCast'] and spell['manaCost'] == 3
            turn = api.request(base, path + '/spells/cast', {'index': index})
            element = 'Cold' if index == 19 else 'Lightning'
            assert turn['messages'] == [f'You feel more resistant to {element}!']
            state = turn['state']
        assert (state['clock'], state['mana']) == (tick, mana)
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == digest
        data = api.request(base, path + '/save', binary_response=True)
        start = int.from_bytes(data[12:14], 'little')
        assert data[start+60:start+64].hex() == rng and data[336:346].hex() == counters
        assert data[start+64] == (1 if index == 42 else 2)


def check_equipment_turns(base):
    # CASTLE2 1040:0bb6 with the 100 and 50 tick costs from 10c8:0ed2.
    # The native scheduler comparison covers elapsed time, map and RNG, not the drag UI.
    for fixture, tick, hold_map, hold_rng, bag_map, bag_rng in [
        ('slow9', 21451, '1599c91ba0a073338e3eff74b26dc0ec6dc3093e921c96d80c5b3cd053a808ac', '0dbf78f8',
         '1143241c0148dea8fb37e755bbcdeb851bfc961c060d113a5e15371563ddfa9e', '2918dbfe'),
        ('glyph20', 120725, 'b9b1d54c0f32d7addb389fbac16f0013ec0d7f69abbe9b8096c2ff0ee919c514', '310d758f',
         'a63456bf6938cec98563b456acf19e82617366c30bde380820da397f10135cbb', '489a5165'),
        ('debt22', 181775, 'e2bf0ce6797b9be1eb165b1553fa79b55e6cdce0351cc946777dca7be6e2beaa', 'a04a590e',
         'a19e052eacdbffeff7edbdb046d48e5c26c2f450846f63041f7f4f4efe08926a', 'd3cd88e3'),
        ('up1167', 132093, '87de4cbdb07eaeba96f9fa795f36e3c9f8922b75a56ee399d1d1c58e13ded2c7', '227d2678',
         '21c1f74e9877096a9a606f71bde9adb595b54bb419efb85f5dcca08c9c9fb9ab', '4167bcae'),
        ('giant822', 121183, 'e478e4b009f94e94ee8b660e9cacd9cbd4a3a47ad2cee3e712bff6078dd66602', 'c8de7038',
         'dde4f48034d0635b57d17da6eb3819f8c56e65543b375e96b8262b29e36a6052', 'eeb4cc96'),
        ('rat7', 11051, 'a745071a952396a3dcdb7f884cefe7d51a86b83072fc28331453ace6ce30d74c', None, None, None),
        ('air21', 181325, 'ed38a60fe87aef6f0f177a03998c47087ef92c435fae7a74686195d26d28b9bc', None, None, None),
    ]:
        data = gzip.decompress((Path(__file__).parent / f'fixtures/shade-{fixture}.sav.gz').read_bytes())
        game = api.request(base, '/api/2/games/load', data, 'application/octet-stream')
        path = '/api/2/games/' + game['id']
        assert game['state']['canTransferHand']
        handle = game['state']['bag'][0]['handle']
        for action, body, clock, digest, rng in [
            ('equip', {'slot': 7, 'handle': handle}, tick, hold_map, hold_rng),
            ('unequip', {'slot': 7}, tick + 50, bag_map, bag_rng),
        ]:
            turn = api.request(base, path + '/items/' + action, body)
            state = turn['state']
            assert state['clock'] == clock, fixture
            assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == digest, fixture
            if fixture == 'rat7':
                assert state['health'] == -1 and state['deathReason'] == 'Killed by a Rat-Man'
                assert turn['messages'].count('The Rat-Man hits you!') == 2
                break
            if fixture == 'air21':
                assert state['health'] == -22 and state['deathReason'] == 'Killed by an Air Elemental'
                assert turn['messages'].count('The Air Elemental buffets you!') == 3
                break
            stream = api.request(base, path + '/save', binary_response=True)
            start = int.from_bytes(stream[12:14], 'little')
            assert stream[start+60:start+64].hex() == rng
            if fixture in ('up1167', 'giant822'):
                holding = action == 'equip'
                if fixture == 'up1167':
                    calendar = '00030400010402' if holding else '00030400020402'
                    assert turn['messages'].count('You feel less resistant to Acid!') == (3 if holding else 0)
                else:
                    calendar = '000302010b0302' if holding else '00030202000302'
                remaining = 3 if fixture == 'giant822' and not holding else 4
                assert stream[start+4:start+11].hex() == calendar
                assert stream[start+64:start+74] == bytes([remaining]) + bytes.fromhex('002600ffff00000000')
            restored = api.request(base, '/api/2/games/load', stream, 'application/octet-stream')['state']
            assert restored['clock'] == clock and restored['map'] == state['map']
            assert bool(restored.get('freeHand')) == (action == 'equip')
            assert len(restored['bag']) == len(game['state']['bag']) - (action == 'equip')


    # Day event 0x90 is pending here as well as in the lethal rat7 case.
    data = gzip.decompress((Path(__file__).parent / 'fixtures/shade-armed7.sav.gz').read_bytes())
    game = api.request(base, '/api/2/games/load', data, 'application/octet-stream')
    path = '/api/2/games/' + game['id']
    assert next(g for g in game['state']['equipment'] if g['slot'] == 2)['canRemove']
    state = api.request(base, path + '/items/unequip', {'slot': 2})['state']
    assert state['clock'] == 12376 and state['health'] == 11
    assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == '90a5a67b738d9977534b3d625a9dc10b4df1c9c5b0191e3c5334f00f3d2a50bb'
    stream = api.request(base, path + '/save', binary_response=True)
    offset = int.from_bytes(stream[12:14], 'little') + 60
    assert stream[offset:offset+4].hex() == '7b27ee69'
    restored = api.request(base, '/api/2/games/load', stream, 'application/octet-stream')['state']
    assert [item['name'] for item in restored['bag']] == ['Normal Morning Star']
    assert not next(g for g in restored['equipment'] if g['slot'] == 2)['handle']


def check_disarm(base):
    # CASTLE2 segment 6 at 0d36. A critical failure queues west movement on Level 11.
    for fixture, x, y, tick, xp, hp, message, rng, map_hash in [
        ('slow9', 22, 41, 21951, 4, 11, 'You disarmed the trap.', '9cb85d3f',
         '0414ecabda335106b0020d7c07b522b30a27624860db67750e599e6adcd62d0a'),
        ('cold14', 22, 21, 114900, 1, 11, 'You failed to disarm the trap.', 'e0f7f6ae',
         '7b18b5609c48cf8cd946233141b3bcea4fdb044754739f74c79f2aac818b06bf'),
        ('berserker16', 30, 29, 51826, 89, 10, 'The Berserker attacks you 2 times and hits you 2 times!\nYou are interrupted!', '95048a3d',
         '68160372ea3eca5a975e58a73ef3ca00715d83768c5e54dba6082480555935b0'),
        ('slow11', 30, 8, 25150, 1, 11, 'You set off the trap!\nYou trigger a hidden glyph!\nYou feel slower', '57db7f2a',
         'ab161c161a028a6fd11551860099170c69ba3607c35bb7ab8dbdae6586693a0b'),
    ]:
        data = gzip.decompress((Path(__file__).parent / f'fixtures/shade-{fixture}.sav.gz').read_bytes())
        game = api.request(base, '/api/2/games/load', data, 'application/octet-stream')
        path = '/api/2/games/' + game['id']
        turn = api.request(base, path + f'/site?action=53&x={x}&y={y}', {})
        state = turn['state']
        assert (state['clock'], state['experience'], state['health'], turn['message']) == (tick, xp, hp, message), fixture
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == map_hash
        stream = api.request(base, path + '/save', binary_response=True)
        offset = int.from_bytes(stream[12:14], 'little') + 60
        assert stream[offset:offset+4].hex() == rng
        restored = api.request(base, '/api/2/games/load', stream, 'application/octet-stream')['state']
        for key in ('map', 'clock', 'experience', 'health', 'x', 'y'):
            assert state[key] == restored[key], (fixture, key)

    for fixture, section, name, expected in [
        ('giant822', 'equipment', 'Enchanted Large Iron Shield',
         ['Weight 6000 g', 'Bulk 50000 cm³', 'While equipped, armor +12', 'While equipped, armor +5']),
        ('up1167', 'bag', 'Small Meteoric Steel Shield', ['Weight 2500 g', 'Bulk 10000 cm³']),
    ]:
        data = gzip.decompress((Path(__file__).parent / f'fixtures/shade-{fixture}.sav.gz').read_bytes())
        state = api.request(base, '/api/2/games/load', data, 'application/octet-stream')['state']
        shield = next(item for item in state[section] if item['name'] == name)
        assert state['itemDetails'][str(shield['handle'])] == expected

    # Synthetic XP boundary, separate from the original-save comparisons above.
    near_level = bytearray(gzip.decompress((Path(__file__).parent / 'fixtures/shade-slow9.sav.gz').read_bytes()))
    near_level[158:166] = (9).to_bytes(4, 'little') * 2
    game = api.request(base, '/api/2/games/load', bytes(near_level), 'application/octet-stream')
    path = '/api/2/games/' + game['id']
    state = api.request(base, path + '/site?action=53&x=22&y=41', {})['state']
    assert state['characterLevel'] == 2 and state['experience'] == 12
    choice = state['levelUpChoices'][0]['index']
    learned = api.request(base, path + '/spells/learn', {'index': choice})['state']
    assert not learned['levelUpChoices'] and learned['clock'] == state['clock']
    stream = api.request(base, path + '/save', binary_response=True)
    restored = api.request(base, '/api/2/games/load', stream, 'application/octet-stream')['state']
    assert restored['experience'] == 12 and restored['spells'] == learned['spells']


def check_door_combat(base):
    # CASTLE2 segment 6, Open 08b2, Close 09f8, Toggle 0b12 on the same loaded floor.
    data = gzip.decompress((Path(__file__).parent / 'fixtures/shade-gate1362.sav.gz').read_bytes())
    game = api.request(base, '/api/2/games/load', data, 'application/octet-stream')
    path = '/api/2/games/' + game['id']
    hit = 'The Abyss Fiend hits you!'
    for action, tick, hp, message, rng, map_hash in [
        (11, 138327, 36, None, 'bfcc2cd6', '2e3ec16fcbf6188fa084a77a1424611fbabba540c456d930e62e0751807cc2da'),
        (22, 138377, 20, f'{hit}\n{hit}', 'cc48ea22', '7ddbc58436b8b2b95ca6903a14b68890d11dde8c85419546d5f438f62c81ee38'),
        (24, 138427, 6, 'The Abyss Fiend burns you!', 'e62ea36a', 'b8efc104ca0cfe12ed9ace6e19f3818d2f8cbac73f974e47c707ccc259db48c4'),
    ]:
        turn = api.request(base, path + f'/door?action={action}&x=38&y=5', {})
        state = turn['state']
        assert (state['clock'], state['health'], turn['message']) == (tick, hp, message)
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == map_hash
        stream = api.request(base, path + '/save', binary_response=True)
        offset = int.from_bytes(stream[12:14], 'little') + 60
        assert stream[offset:offset+4].hex() == rng


def check_look(base):
    for fixture, expected in [
        ('shade-acid442', {
            (52, 11): ['The dungeon floor', 'Broken Pack', 'A Scroll'], (0, 0): ['Unexplored.'],
            (54, 6): ['An open door'], (52, 5): ['Rock'], (3, 38): ['A pit'],
            (47, 41): ['The dungeon floor'], (53, 58): ['The dungeon floor']}),
        ('shade-corridor8', {(9, 21): ['A closed door']}),
        ('shade-bull1297', {(25, 4): ['The dungeon floor', 'Bull-Man (barely scratched)']}),
        ('shade-goblin5', {(27, 28): ['The dungeon floor', 'A Scroll', 'Large Snake (slightly injured)']}),
        ('shade-air21', {(56, 40): ['The dungeon floor', 'Air Elemental (uninjured)']}),
    ]:
        data = gzip.decompress((Path(__file__).parent / 'fixtures' / f'{fixture}.sav.gz').read_bytes())
        game = api.request(base, '/api/2/games/load', data, 'application/octet-stream')
        path = '/api/2/games/' + game['id']
        before = api.request(base, path + '/save', binary_response=True)
        for (x, y), lines in expected.items():
            actual = api.request(base, f'{path}/look?x={x}&y={y}')
            assert actual == lines, (fixture, x, y, actual)
        assert api.request(base, path + '/save', binary_response=True) == before
        if fixture == 'shade-corridor8':
            for action, tick, text in [(22, 10301, 'A closed door'), (11, 10351, 'An open door'),
                                       (22, 10401, 'A closed door'), (24, 10451, 'An open door')]:
                turn = api.request(base, path + f'/door?action={action}&x=25&y=22', {})
                assert turn['state']['clock'] == tick
                saved = api.request(base, path + '/save', binary_response=True)
                if tick == 10301:
                    assert turn['message'] == 'Nothing there to close!' and saved == before
                game = api.request(base, '/api/2/games/load', saved, 'application/octet-stream')
                path = '/api/2/games/' + game['id']
                assert api.request(base, path + '/look?x=25&y=22') == [text]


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
                    if not stage:
                        check_look(base)
                        check_door_combat(base)
                        check_disarm(base)
                        check_equipment_turns(base)
                        check_level_nine_melee(base)
                        check_level_ten_thief(base)
                        check_level_eleven_landing(base)
                        check_level_eleven_melee(base)
                        check_level_thirteen_giant(base)
                        melee = Path(__file__).parent / 'fixtures/shade-hill-melee13.json.gz'
                        for suffix in json.loads(gzip.decompress(melee.read_bytes())):
                            check_shade_route(base, 'giant13', suffix)
                        check_shade_route(base, 'fire19', dexterity=38)
                        for floor in range(13, 21):
                            check_shade_route(base, f'pass{floor}', dexterity=38)
                        for route in ('wait', 'lure'):
                            trace = Path(__file__).parent / f'fixtures/shade-hill-{route}13.json.gz'
                            check_shade_route(base, 'giant13', json.loads(gzip.decompress(trace.read_bytes())), dexterity=38)
                        # CASTLE2 health rest and Search both interrupt before the same paralysis wait.
                        search = Path(__file__).parent / 'fixtures/shade-search13.json.gz'
                        last = json.loads(gzip.decompress(search.read_bytes()))[-1]
                        check_shade_route(base, 'search13', [dict(last, action=59)])
                        for branch in ('wraith11', 'pass11', 'pass12', 'giant13', 'glob13', 'dragon13',
                                       'pursuit13', 'para13', 'bear13', 'trail13', 'search13', 'roll13', 'wolf14', 'wolf15', 'spectre16', 'glyph18', 'devil19', 'sleep19', 'red19', 'red20', 'walk20', 'stone20', 'green21', 'water21', 'air21', 'ice21', 'gate21', 'frost21'):
                            check_shade_route(base, branch)
                        check_shade_route(base, 'bookpath19', dexterity=38)
                        check_shade_route(base, 'carryspell19', dexterity=38)
                        check_shade_route(base, 'carryspell20', dexterity=38)
                        check_shade_route(base, 'evadeblue20', dexterity=38)
                        check_shade_route(base, 'diagtrap21', dexterity=38)
                        check_shade_route(base, 'northspell22', dexterity=38)
                        check_shade_route(base, 'trapspell23', dexterity=38)
                        check_shade_route(base, 'trapspell24', dexterity=38)
                        check_shade_route(base, 'eastspell25', dexterity=38)
                        check_shade_route(base, 'eastspell27', dexterity=38)
                        check_shade_route(base, 'flight27', dexterity=38)
                        check_shade_route(base, 'ridge27', dexterity=43)
                        check_shade_route(base, 'statue27', dexterity=43)
                        check_shade_route(base, 'westfog27', dexterity=43)
                        check_shade_route(base, 'pursuit26', dexterity=43)
                        check_shade_route(base, 'back25', dexterity=43)
                        check_cold_bolt_scroll(base)
                        check_level27_vampire_melee(base)
                        check_level27_melee_year(base)
                        check_level27_spell_year(base)
                        check_level27_vampire_pursuit(base)
                        check_level27_unseen_door(base)
                        check_equipped_return(base)
                        check_equipped_six(base)
                        check_equipped_traps_and_creeper(base)
                        check_equipped_routes(base)
                        check_equipped_nine(base)
                        check_equipped_ghost(base)
                        check_fresh_slime(base)
                        check_fresh_north_road(base)
                        check_fresh_road_goblin(base)
                        check_helm_pursuit(base)
                        check_level27_fire_escape(base)
                        check_level27_phase_pursuit(base)
                        check_level27_blue_dragon(base)
                        check_level27_slowing_glyph(base)
                        check_level27_slowing_gas(base)
                        check_surtur_double_gate(base)
                        check_surtur_whirlwind(base)
                        check_five_mana_sleep(base)
                        check_white_wolf_scrolls(base)
                        check_wight_pursuit(base)
                        check_level25_arrow_trap(base)
                        check_shade_route(base, 'lure20', dexterity=38)
                        check_shade_route(base, 'cross21', dexterity=38)
                        check_shade_route(base, 'loot21', dexterity=38)
                        check_dungeon_resistances(base)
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
                        imported = check_market(browser, folder.parent / 'imported-market.sav', imported=True)
                        if stage:
                            assert imported == original_import
                        else:
                            original_import = imported
                        market = check_market(browser, folder.parent / 'market.sav')
                        if stage:
                            assert market == original_market
                        else:
                            original_market = market
                            check_site_actions(browser, folder, base)
                        print(f'PASS Firefox {browser.version} both episodes, stage {stage + 1}')
                    finally:
                        browser.close()
                finally:
                    server.terminate()


if __name__ == '__main__':
    main(Path(sys.argv[1]).resolve(strict=True))
