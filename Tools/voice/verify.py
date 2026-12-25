"""Check the voice line table still matches the game.

Recorded clips are found by the words on screen, so a line reworded after it
was recorded silently loses its voice: the game keeps playing, the blip comes
back, and nobody notices until someone replays that scene with the sound on.

This is the guard. It fails when a line in the table no longer exists in the
game, and names the id so it is obvious which take has to be redone or which
reword has to be undone.

    python3 Tools/voice/verify.py

Run from the repository root. Exit status 1 means drift.
"""
import glob
import os
import re
import sys

import yaml

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from textkey import norm

TABLE = 'Assets/_Project/Data/Voice/voice_lines.tsv'
CASES = 'Assets/_Project/Data/Cases'
SCRIPTS = [
    'Assets/_Project/Scripts/Runtime/AhaVoice.cs',
    'Assets/_Project/Scripts/Runtime/CaseBuilderScreen.cs',
    'Assets/_Project/Scripts/Runtime/Prologue.cs',
    'Assets/_Project/Scripts/Runtime/HomeEnding.cs',
    'Assets/_Project/Scripts/Runtime/HouseText.cs',
    'Assets/_Project/Scripts/Runtime/WoodsText.cs',
    'Assets/_Project/Scripts/Runtime/DailyText.cs',
    'Assets/_Project/Scripts/Runtime/GalleryText.cs',
    'Assets/_Project/Scripts/Runtime/Thoughts.cs',
]




def load_asset(path):
    text = open(path).read()
    text = re.sub(r'^%YAML.*$|^%TAG.*$', '', text, flags=re.M)
    text = re.sub(r'^--- !u!\d+ &\d+.*$', '---', text, flags=re.M)
    return yaml.safe_load(text)['MonoBehaviour']


def game_strings():
    """Every string the game can put on screen, normalised."""
    out = set()

    def walk(value):
        if isinstance(value, str):
            if len(value.strip()) > 3:
                out.add(norm(value))
        elif isinstance(value, dict):
            for item in value.values():
                walk(item)
        elif isinstance(value, list):
            for item in value:
                walk(item)

    for path in glob.glob(f'{CASES}/**/*.asset', recursive=True):
        walk(load_asset(path))

    # Lines written as C# literals. Adjacent literals are joined, because
    # "a" + "b" across two source lines is one line of dialogue.
    for path in SCRIPTS:
        src = open(path).read()
        for chunk in re.findall(r'(?:"(?:[^"\\]|\\.)*"\s*\+?\s*)+', src):
            parts = re.findall(r'"((?:[^"\\]|\\.)*)"', chunk)
            joined = ''.join(parts).replace('\\"', '"').replace('\\n', '\n')
            if len(joined.strip()) > 3:
                out.add(norm(joined))

    return out


def main():
    rows = []
    for raw in open(TABLE).read().split('\n'):
        if not raw or raw.startswith('#'):
            continue
        cell = raw.split('\t')
        if len(cell) >= 3:
            rows.append((cell[0], cell[1], cell[2].replace('\\n', '\n')))

    known = game_strings()

    drifted, missing = [], []
    for ids, status, text in rows:
        if status == 'MISSING':
            missing.append(ids)
        elif status.endswith('built as it runs'):
            continue            # put together from pieces, so it is not written down anywhere to be found
        elif norm(text) not in known:
            drifted.append((ids, text))

    print(f'Voice: {len(rows)} lines in the table, '
          f'{len(rows) - len(drifted) - len(missing)} still match the game.')

    if missing:
        print(f'  {len(missing)} not in the game yet (expected): '
              f'{", ".join(missing)}')

    for ids, text in drifted:
        print(f'  DRIFTED  {ids}')
        print(f'           table: {text.splitlines()[0][:100]}')
        print('           The game no longer has this line. Either the reword '
              'was not meant, or the take needs redoing.')

    if drifted:
        print(f'\n{len(drifted)} line(s) have drifted away from the game.')
        return 1

    print('No drift.')
    return 0


if __name__ == '__main__':
    sys.exit(main())
