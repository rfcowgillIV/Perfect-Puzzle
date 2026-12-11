"""Pair each script id with the exact on-screen game string it belongs to.

The script's text is the performable version - narration stripped, split
quotes merged - so it is often NOT a substring of what the game displays.
The clip has to be found from the displayed line, so every id needs the
displayed string, not the spoken one. Most pair by containment; the rest are
paired here by similarity and then frozen into a reviewed overrides file.
"""
import difflib, glob, json, os, re, sys, yaml

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from textkey import flat, norm

ROOT = 'Assets/_Project/Data/Cases'
CS = ['Assets/_Project/Scripts/Runtime/AhaVoice.cs',
      'Assets/_Project/Scripts/Runtime/CaseBuilderScreen.cs',
      'Assets/_Project/Scripts/Runtime/Prologue.cs',
      'Assets/_Project/Scripts/Runtime/HomeEnding.cs']


def load(p):
    t = open(p).read()
    t = re.sub(r'^%YAML.*$|^%TAG.*$', '', t, flags=re.M)
    t = re.sub(r'^--- !u!\d+ &\d+.*$', '---', t, flags=re.M)
    return yaml.safe_load(t)['MonoBehaviour']

guid = {}
for m in glob.glob(ROOT + '/**/*.asset.meta', recursive=True):
    guid[re.search(r'guid: (\w+)', open(m).read()).group(1)] = m[:-5]

strings = []
def walk(v, where):
    if isinstance(v, str):
        if len(v.strip()) > 3: strings.append((norm(v), where))
    elif isinstance(v, dict):
        if 'guid' in v and len(v) <= 3:
            g = v.get('guid')
            if g in guid: walk(load(guid[g]), guid[g])
        else:
            for x in v.values(): walk(x, where)
    elif isinstance(v, list):
        for x in v: walk(x, where)

for f in glob.glob(f'{ROOT}/**/*.asset', recursive=True):
    walk(load(f), f)

for f in CS:
    src = open(f).read()
    for chunk in re.findall(r'(?:"(?:[^"\\]|\\.)*"\s*\+?\s*)+', src):
        parts = re.findall(r'"((?:[^"\\]|\\.)*)"', chunk)
        joined = ''.join(parts).replace('\\"', '"').replace('\\n', '\n')
        if len(joined.strip()) > 3: strings.append((norm(joined), f))

# de-duplicate, keep first sighting
seen, pool = set(), []
for s, w in strings:
    if s not in seen:
        seen.add(s); pool.append((s, w))

json.dump([s for s, _ in pool], open('/tmp/pool.json', 'w'))

rows = json.load(open(sys.argv[1]))
out, overrides = [], []
for r in rows:
    spoken = norm(r['text'].split('\n')[0])
    low = flat(spoken).lower()
    hits = [(s, w) for s, w in pool if low in s.lower()]
    if hits:
        hits.sort(key=lambda sw: len(sw[0]))
        out.append(dict(r, game=hits[0][0], how='contained', src=hits[0][1]))
        continue
    best, score = None, 0.0
    for s, w in pool:
        q = difflib.SequenceMatcher(None, low, flat(s).lower()).ratio()
        if q > score: best, score = (s, w), q
    out.append(dict(r, game=best[0] if best else '', how=f'similar {score:.2f}',
                    src=best[1] if best else ''))
    overrides.append((r['id'], spoken, best[0] if best else '', score))

json.dump(out, open('/tmp/paired.json', 'w'), indent=1)
print(f'{sum(1 for o in out if o["how"] == "contained")} contained, {len(overrides)} by similarity\n')
for lid, spoken, game, score in sorted(overrides, key=lambda x: x[3]):
    print(f'--- {lid}  ({score:.2f})')
    print(f'    script: {spoken[:150]}')
    print(f'    game  : {game[:150]}')
