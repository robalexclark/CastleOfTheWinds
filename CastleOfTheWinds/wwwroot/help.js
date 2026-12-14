(() => {
    const button = document.getElementById('open-help');
    const episode = button.dataset.episode;
    const dialog = document.createElement('dialog');
    dialog.id = 'game-help';
    dialog.setAttribute('aria-labelledby', 'help-title');
    dialog.innerHTML = `
        <header><h2 id="help-title">Episode ${episode === '1' ? 'I' : 'II'} Help</h2>
            <form method="dialog"><button>Close</button></form></header>
        <label>Search topics <input type="search" autofocus></label>
        <span role="status"></span>
        <div><select size="12" aria-label="Topics"></select>
        <article tabindex="0" aria-label="Topic text"></article></div>
        <small>Original Windows instructions. Some controls differ in this browser edition.</small>`;
    document.body.append(dialog);
    const search = dialog.querySelector('input');
    const list = dialog.querySelector('select');
    const text = dialog.querySelector('article');
    const status = dialog.querySelector('[role=status]');
    let topics;

    function show() {
        text.replaceChildren();
        if (list.selectedIndex < 0) return;
        const [title, lines] = topics[list.value];
        if (title === 'Order Information') {
            const notice = document.createElement('strong');
            notice.textContent = 'Historical information only. Prices and addresses are obsolete. No orders are accepted.';
            text.append(notice);
        }
        for (const line of lines) {
            if (line.startsWith('data:image/bmp;base64,')) {
                const icon = new Image();
                icon.alt = '';
                icon.src = line;
                text.append(icon);
            } else {
                const p = document.createElement('p');
                p.textContent = line;
                text.append(p);
            }
        }
        text.scrollTop = 0;
    }

    function filter() {
        const query = search.value.trim().toLowerCase();
        list.replaceChildren();
        let exact = -1;
        topics.forEach(([title, lines], index) => {
            if (title.toLowerCase().includes(query) ||
                lines.some(line => !line.startsWith('data:') && line.toLowerCase().includes(query))) {
                if (title.toLowerCase() === query) exact = list.length;
                list.add(new Option(title, index));
            }
        });
        status.textContent = list.length ? `${list.length} matching topics` : 'No matching topics';
        list.selectedIndex = exact >= 0 ? exact : 0;
        show();
    }

    button.addEventListener('click', async () => {
        dialog.showModal();
        search.focus();
        if (topics) return;
        status.textContent = 'Loading…';
        try {
            const response = await fetch(`/help-${episode}.json`);
            if (!response.ok) throw new Error(response.status);
            topics = await response.json();
            filter();
        } catch {
            status.textContent = 'Help could not load. Close and reopen to retry.';
        }
    });
    document.addEventListener('keydown', event => {
        if (event.key !== 'F1') return;
        event.preventDefault();
        if (!dialog.open && !event.repeat) button.click();
    });
    search.addEventListener('input', () => { if (topics) filter(); });
    list.addEventListener('change', show);
})();
