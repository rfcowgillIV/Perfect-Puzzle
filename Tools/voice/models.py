"""Did he read the ids aloud in this take, or not?

Two models of the same file:
  A - id, pause, line, pause, ...  (2N segments, lines are the odd ones)
  B - line, pause, line, ...       (N segments, every segment is a line)

Both are scored by how well the line durations track the length of the text
they would be assigned. The better fit wins. Guessing wrong means every clip
in the file is the wrong half of a line, so it is worth the test.
"""
import json, os, sys
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from segment import envelope, segments, FRAME
from split import TAKES


def fit(rms, floor, want, chars, every_other):
    out = []
    for gap in [round(g, 2) for g in np.arange(0.20, 3.00, 0.02)]:
        segs = segments(rms, int(gap / FRAME), floor)
        if len(segs) != want:
            continue
        lines = segs[1::2] if every_other else segs
        durs = np.array([b - a for a, b in lines])
        if len(durs) < 3:
            r = 1.0
        else:
            r = float(np.corrcoef(durs, np.array(chars, float))[0, 1])
        if np.isnan(r):
            r = 0.0
        out.append((r, gap, segs))
    return max(out, key=lambda o: o[0]) if out else None


by = json.load(open('/tmp/by_speaker.json'))
for stem, pre, cut in TAKES:
    ids = by[pre][cut[0]:cut[1]] if cut else by[pre]
    chars = [c for _, c in ids]
    n = len(ids)

    rms, _ = envelope(f'wav/{stem}.wav')
    floor = max(np.percentile(rms, 20) * 4, rms.max() * 0.02)

    a = fit(rms, floor, 2 * n, chars, True)
    b = fit(rms, floor, n, chars, False)

    sa = f'{a[0]:+.3f}@{a[1]:.2f}' if a else '   --   '
    sb = f'{b[0]:+.3f}@{b[1]:.2f}' if b else '   --   '
    win = 'A (ids spoken)' if (a and (not b or a[0] >= b[0])) else ('B (no ids)' if b else 'neither')
    print(f'{stem:12} n={n:2}   A {sa}   B {sb}   -> {win}')
