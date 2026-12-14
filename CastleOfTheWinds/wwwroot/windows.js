(() => {
    const game = document.getElementById('game');
    const viewport = document.getElementById('viewport');
    const message = document.getElementById('message');
    const items = game.querySelector('.items');
    const panels = document.createElement('div');
    panels.id = 'panels';
    panels.innerHTML = `
        <details id="window-menu">
            <summary>Windows</summary>
            <label>Map height <input id="map-height" type="range" min="25" max="85" value="72"></label>
            <label>Status width <input id="status-width" type="range" min="25" max="65" value="40"></label>
            <button type="button" id="arrange-all">Arrange All</button>
            <button type="button" id="tile-items">Arrange inventory</button>
            <label><input type="checkbox" id="auto-arrange"> Auto Arrange inventory</label>
        </details>
        <div id="readouts"><div id="description" tabindex="0" aria-label="Description"></div></div>`;
    game.prepend(panels);
    const readouts = panels.querySelector('#readouts');
    panels.insertBefore(viewport, readouts);
    readouts.append(game.querySelector('.statusbar'));

    // Creation and load errors must remain visible when the game is hidden.
    const outside = document.createComment('message');
    message.before(outside);
    const history = document.createElement('div');
    history.id = 'message-history';
    const description = panels.querySelector('#description');
    description.append(history);
    function placeMessage() {
        log.takeRecords();
        history.replaceChildren();
        if (game.hidden) outside.after(message);
        else description.append(message);
    }
    const log = new MutationObserver(changes => {
        if (game.hidden || !description.contains(message)) return;
        for (const change of changes) {
            for (const node of change.removedNodes) {
                if (!node.textContent.trim() || node.textContent === message.textContent) continue;
                const line = document.createElement('p');
                line.textContent = node.textContent;
                history.append(line);
                if (history.childElementCount > 29) history.firstChild.remove();
            }
        }
        description.scrollTop = description.scrollHeight;
    });
    new MutationObserver(placeMessage).observe(game, {attributes: true, attributeFilter: ['hidden']});
    log.observe(message, {childList: true});
    placeMessage();

    const height = panels.querySelector('#map-height');
    const width = panels.querySelector('#status-width');
    function resize() {
        const center = viewport.scrollTop + viewport.clientHeight / 2;
        viewport.style.maxHeight = height.value + 'vh';
        readouts.style.setProperty('--status-width', width.value + '%');
        viewport.scrollTop = center - viewport.clientHeight / 2;
    }
    height.oninput = width.oninput = resize;
    panels.querySelector('#arrange-all').onclick = () => {
        height.value = height.defaultValue;
        width.value = width.defaultValue;
        resize();
    };

    const auto = panels.querySelector('#auto-arrange');
    const tile = panels.querySelector('#tile-items');
    function arrange(enabled) {
        items.classList.toggle('tiled', enabled);
        tile.setAttribute('aria-pressed', String(enabled));
    }
    tile.onclick = () => arrange(!items.classList.contains('tiled'));
    auto.onchange = () => {
        tile.disabled = auto.checked;
        arrange(auto.checked);
    };
    // Grid auto-placement reflows visible panels as containers open and close.
    items.addEventListener('toggle', () => arrange(auto.checked), true);
    new MutationObserver(changes => {
        if (changes.some(c => c.target.parentElement === items && c.target.hidden !== (c.oldValue !== null)))
            arrange(auto.checked);
    }).observe(items, {
        attributes: true, subtree: true, attributeFilter: ['hidden'], attributeOldValue: true
    });
})();
