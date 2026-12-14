"""Split each long take into one clip per line.

The take runs: spoken id, pause, the line, pause, next id. Lines also pause
inside themselves, so a gap threshold chosen only to produce the right NUMBER
of segments can happily split mid-line and still look correct.

So every threshold that gives the right count is scored, and the best kept:
the line segments should track the length of their text, and the spoken ids
should all be about the same length as each other. A split that gets both
right is unlikely to be wrong.
"""
import json, os, sys
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from segment import envelope, segments, FRAME

TAKES = [
    ('Gola_01', 'gola', None), ('Captain_01', 'captain', None),
    ('Clue_01', 'clue', None), ('Cluette_01', 'cluette', None),
    ('Madam_01', 'madame', None), ('Dial_01', 'dial', None),
    ('Aha_01', 'aha', (0, 8)), ('Aha_v1', 'aha', (8, 16)),
    ('aha_09', 'aha', (16, 17)), ('Brandon_01', 'brandon', None),
]


def score(lines, tags, chars):
    durs = np.array([b - a for a, b in lines])
    if len(durs) > 2:
        r = float(np.corrcoef(durs, np.array(chars, float))[0, 1])
    else:
        r = 1.0
    if np.isnan(r):
        r = 0.0

    t = np.array([b - a for a, b in tags])
    # Spoken ids are all the same few words, so they should be alike. A split
    # that has swallowed a line into an id slot shows up here.
    spread = float(t.std() / max(t.mean(), 1e-6))
    return r - 0.5 * spread, r, spread


def best_split(path, chars):
    rms, _ = envelope(path)
    quiet = np.percentile(rms, 20)
    floor = max(quiet * 4, rms.max() * 0.02)
    want = 2 * len(chars)

    found = []
    for gap in [round(g, 2) for g in np.arange(0.20, 2.40, 0.02)]:
        segs = segments(rms, int(gap / FRAME), floor)
        if len(segs) != want:
            continue
        s, r, spread = score(segs[1::2], segs[0::2], chars)
        found.append((s, gap, segs, r, spread))

    if not found:
        return None
    return max(found, key=lambda f: f[0])


if __name__ == '__main__':
    by = json.load(open('/tmp/by_speaker.json'))
    plan, trouble = {}, []

    for stem, pre, cut in TAKES:
        ids = by[pre][cut[0]:cut[1]] if cut else by[pre]
        chars = [c for _, c in ids]
        got = best_split(f'wav/{stem}.wav', chars)

        if got is None:
            trouble.append((stem, len(ids), 'no threshold gives the right count'))
            print(f'{stem:12} -- no clean split for {len(ids)} lines')
            continue

        s, gap, segs, r, spread = got
        flag = '' if (r > 0.85 and spread < 0.45) else '   <-- CHECK'
        print(f'{stem:12} gap={gap:.2f}  r={r:+.3f}  id-spread={spread:.2f}{flag}')
        if flag:
            trouble.append((stem, len(ids), f'r={r:.2f} spread={spread:.2f}'))

        plan[stem] = [{'id': lid, 'start': a, 'end': b}
                      for (lid, _), (a, b) in zip(ids, segs[1::2])]

    json.dump(plan, open('/tmp/plan.json', 'w'), indent=1)
    json.dump(trouble, open('/tmp/trouble.json', 'w'), indent=1)
    print(f'\n{sum(len(v) for v in plan.values())} lines mapped, '
          f'{len(trouble)} take(s) needing an ear')
