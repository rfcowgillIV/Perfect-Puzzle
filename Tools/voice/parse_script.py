"""Pull id -> spoken-text pairs out of the exported recording script.

The script doc is the authority: it is what Freddie reads from, so its ids are
the ones the clips will be named after. Regenerating them from the case data
independently would risk a silent drift between what he records and what the
game looks for.
"""
import re, sys, json

src = open(sys.argv[1]).read()

def clean(s):
    s = s.replace('\\_', '_').replace('\\~', '~').replace('\\*', '*')
    return s.strip()

def unwrap(s):
    s = clean(s)
    s = re.sub(r'^\*\*\s*', '', s)
    s = re.sub(r'\s*\*\*$', '', s)
    s = s.strip()
    if len(s) >= 2 and s[0] in '"“' and s[-1] in '"”':
        s = s[1:-1]
    return s.strip()

lines = src.split('\n')
speaker = None
out = []           # (id, speaker, text, stage)
seen = set()

# --- character lines: **id** — *stage*  then one or more "> **"..."**" blocks
i = 0
while i < len(lines):
    ln = lines[i]
    m = re.match(r'^##\s+(.*)$', ln)
    if m:
        speaker = clean(m.group(1))
    m = re.match(r'^\*\*([a-z0-9\\_]+)\*\*\s*(?:—|--)\s*(.*)$', ln)
    if m:
        lid = clean(m.group(1))
        stage = clean(m.group(2)).strip('*')
        body = []
        j = i + 1
        while j < len(lines) and (lines[j].startswith('>') or lines[j].strip() == ''):
            if lines[j].startswith('>'):
                t = unwrap(lines[j][1:])
                if t:
                    body.append(t)
            elif body:
                break
            j += 1
        if body:
            if lid in seen:
                print('DUPLICATE ID', lid, file=sys.stderr)
            seen.add(lid)
            out.append((lid, speaker, '\n'.join(body), stage))
        i = j
        continue
    i += 1

# --- narrator tables: | `n_c1_card` | Where | Line |
section = None
for ln in lines:
    m = re.match(r'^###?\s+(.*)$', ln)
    if m:
        section = clean(m.group(1))
    m = re.match(r'^\|\s*`?([a-z0-9\\_]+)`?\s*\|(.*)\|\s*$', ln)
    if m and m.group(1).replace('\\', '').startswith('n_'):
        # Some tables carry a "Where" column and some do not, so the line is
        # always the LAST cell and anything between is placement.
        lid = clean(m.group(1))
        cells = [clean(c) for c in m.group(2).split('|')]
        text = cells[-1]
        where = ' '.join(cells[:-1]).strip()
        if lid in seen:
            print('DUPLICATE ID', lid, file=sys.stderr)
            continue
        seen.add(lid)
        out.append((lid, 'The detective', text, f'{section} — {where}'))

print(json.dumps([{'id': a, 'speaker': b, 'text': c, 'stage': d} for a, b, c, d in out], indent=1))
