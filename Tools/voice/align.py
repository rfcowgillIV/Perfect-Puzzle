"""Cut each take on the spoken ids.

He announces every line - "Gola O-one", "Dial 01", "Brandon05" - so the
announcements are the cut points, and the number in each one is a checkable
claim about which line follows. That beats inferring boundaries from pauses,
which fails whenever a line pauses inside itself, and it survives retakes:
if an id is announced twice, the later take is the one kept.
"""
import json, re, sys
from difflib import SequenceMatcher

NAMES = {'gola': ['gola', 'golah', 'gol'], 'captain': ['captain', 'cap'],
         'clue': ['clue'], 'cluette': ['cluette', 'cluet', 'clueette'],
         'madame': ['madame', 'madam', 'madaam'], 'dial': ['dial', 'dile'],
         'aha': ['aha', 'ahah', 'ha'], 'brandon': ['brandon', 'branden']}

WORD_NUM = {'one': 1, 'two': 2, 'three': 3, 'four': 4, 'five': 5,
            'six': 6, 'seven': 7, 'eight': 8, 'nine': 9}


def letters(s):
    return re.sub(r'[^a-z]', '', s.lower())


def digits(s):
    # The LAST number in the token, because the name is often stuck to it and
    # names contain letters that look like numbers: "Brandon05" must read as 5,
    # not as the o in Brandon. "O1" is heard as the digits it contains.
    m = list(re.finditer(r'(v?)(\d+)', s.lower()))
    if not m:
        return None
    last = m[-1]
    return ('v' if last.group(1) else '') + last.group(2)


def find_markers(words, prefix):
    """Every point where he announces a line, as (word index, spoken number)."""
    alts = NAMES[prefix]
    out = []
    for i, w in enumerate(words):
        t = letters(w['w'])
        if not t:
            continue
        hit = any(SequenceMatcher(None, t[:len(a) + 2], a).ratio() > 0.8 for a in alts)
        if not hit:
            continue

        # The number may be stuck to the name ("Brandon05"), or follow it a
        # word or two later ("Captain Constraint 01"), or be spelled out
        # ("Aha, oh, nine"). Look along a little way for it, and stop at the
        # first one so the line's own words are never mistaken for the id.
        num, end = digits(w['w']), i
        if num is None:
            for j in range(i + 1, min(i + 4, len(words))):
                t = letters(words[j]['w'])
                d = digits(words[j]['w'])

                if d is None and t in ('oh', 'o') and j + 1 < len(words):
                    # "oh nine" is 09.
                    nxt = letters(words[j + 1]['w'])
                    if nxt in WORD_NUM:
                        num, end = '0' + str(WORD_NUM[nxt]), j + 1
                        break
                    dd = digits(words[j + 1]['w'])
                    if dd is not None:
                        num, end = '0' + dd, j + 1
                        break

                if d is None and t in WORD_NUM:
                    d = str(WORD_NUM[t])
                if d is not None:
                    num, end = d, j
                    break
        if num is not None:
            out.append((i, end, num))
    return out


def want_num(line_id):
    tail = line_id.rsplit('_', 1)[1]
    return 'v' + str(int(tail[1:])) if tail.startswith('v') else str(int(tail)).zfill(2)


def norm_num(n):
    if n.startswith('v'):
        return 'v' + str(int(n[1:]))
    return str(int(n)).zfill(2)


TAKES = [('Gola_01', 'gola', None), ('Captain_01', 'captain', None),
         ('Clue_01', 'clue', None), ('Cluette_01', 'cluette', None),
         ('Madam_01', 'madame', None), ('Dial_01', 'dial', None),
         ('Aha_01', 'aha', (0, 8)), ('Aha_v1', 'aha', (8, 16)),
         ('aha_09', 'aha', (16, 17)), ('Brandon_01', 'brandon', None)]

words_all = json.load(open('/tmp/words.json'))
by = json.load(open('/tmp/by_speaker.json'))

plan, problems = {}, []
for stem, pre, cut in TAKES:
    ids = [i for i, _ in (by[pre][cut[0]:cut[1]] if cut else by[pre])]
    words = words_all[stem]
    marks = find_markers(words, pre)

    # A number announced twice means a retake: keep the last one.
    best = {}
    for a, b, num in marks:
        best[norm_num(num)] = (a, b)

    rows, missing = [], []
    starts = sorted(best.items(), key=lambda kv: kv[1][0])
    for n, (a, b) in starts:
        nxt = [s for _, (s, _) in starts if s > a]
        stop = min(nxt) if nxt else len(words)
        if b + 1 >= stop:
            continue
        rows.append({'num': n,
                     'start': words[b + 1]['s'],
                     'end': words[stop - 1]['e']})

    got = {r['num']: r for r in rows}
    mapped = []
    for lid in ids:
        n = want_num(lid)
        if n in got:
            mapped.append({'id': lid, 'start': got[n]['start'], 'end': got[n]['end']})
        else:
            missing.append(lid)

    extra = [n for n in got if n not in {want_num(i) for i in ids}]
    flag = ''
    if missing or extra:
        flag = f'   missing={missing} unexpected={extra}'
        problems.append((stem, missing, extra))

    print(f'{stem:12} {len(mapped):2}/{len(ids):2} lines{flag}')
    plan[stem] = mapped

json.dump(plan, open('/tmp/plan.json', 'w'), indent=1)
total = sum(len(v) for v in plan.values())
print(f'\n{total} lines located' + ('' if not problems else f', {len(problems)} take(s) with gaps'))
