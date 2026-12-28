"""Generate local topic data for the supplied WinHelp 3.0 files using helpdeco."""
import base64
import json
import re
import shutil
import subprocess
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]


def topic(page, folder):
    _, title, body = re.split(r'\{\\up \$\} (.*?)\}\n', page)
    # The compiled keyword lists span unrelated topics. Index the visible text instead.
    body = re.sub(r'\{\\v TOPIC-?\d+\}', '', body)
    body = re.sub(r'\\tab\b ?', '\t', body)
    body = re.sub(r'\\[a-z]+-?\d* ?', '', body)
    lines = []
    for line in body.splitlines():
        line = line.strip().rstrip('}')
        if match := re.match(r'\\\{bml (bm\d+\.bmp)\\\}', line):
            image = (folder / match[1]).read_bytes()
            lines.append('data:image/bmp;base64,' + base64.b64encode(image).decode())
            line = line[match.end():]
        if line:
            assert not set(line).intersection('\\{}'), line
            lines.append(line)
    assert lines
    return [title, lines]


(ROOT / 'recovered').mkdir(exist_ok=True)
for episode, count in ((1, 109), (2, 128)):
    with tempfile.TemporaryDirectory() as temp:
        folder = Path(temp)
        name = f'CASTLE{episode}'
        source = ROOT.parent / 'castwind' / f'castle{episode}' / (name + '.HLP')
        shutil.copyfile(source, folder / source.name)
        subprocess.run(['helpdeco', source.name], cwd=folder, check=True)
        pages = (folder / (name + '.rtf')).read_text(encoding='cp1252').split(r'\page')
        topics = [topic(page, folder) for page in pages]
        assert len(topics) == count
        (ROOT / 'recovered' / f'help-{episode}.json').write_text(json.dumps(topics, indent=2) + '\n')
