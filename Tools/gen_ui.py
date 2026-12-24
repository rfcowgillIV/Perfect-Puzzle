#!/usr/bin/env python3
"""
The frame round a panel, the face of a button, and the cloud a thought comes in.

All of them are nine-sliced and drawn at three canvas units to a pixel, which is close
to the size of a pixel in the rooms behind them. The button is grey because the
game tints it: selected, disabled and Home's brown are all the same picture.

    python3 Tools/gen_ui.py
"""
from pathlib import Path
import numpy as np
from PIL import Image
OUT = Path(__file__).resolve().parent.parent / "Assets/_Project/Art/UI"
INK, DEEP, MID, LIT, HOT = (14, 11, 20), (92, 56, 26), (176, 122, 48), (230, 180, 84), (255, 230, 158)

def panel(n=20):
    a = np.zeros((n, n, 4), np.uint8); m = n-1
    def box(k, tl, br, al=255): a[k, k:n-k] = a[k:n-k, k] = (*tl, al); a[m-k, k:n-k] = a[k:n-k, m-k] = (*br, al)
    box(0, INK, INK); box(1, LIT, MID); box(2, DEEP, DEEP); box(3, INK, INK, 150)
    for cy in (0, 1):                                              # a stud in each corner
        for cx in (0, 1):
            for y in range(6):
                for x in range(6):
                    Y, X = (y if not cy else m-y), (x if not cx else m-x); e = max(x, y) == 5 or min(x, y) == 0; r = 1 <= x <= 4 and 1 <= y <= 4
                    if r: a[Y, X] = (*(HOT if (Y % (m-4) < 3 and X % (m-4) < 3 and x in (2,) and y in (2,)) else DEEP if x in (1, 4) and y in (1, 4) else LIT if (x+y if not (cx or cy) else y) < 5 else MID), 255)
                    elif e: a[Y, X] = (*INK, 255)
            a[0 if not cy else m, 0 if not cx else m] = 0
    Image.fromarray(a).save(OUT/"frame_panel.png")

def button(n=14):
    v = np.full((n, n), 222); m = n-1
    v[1, 1:m] = 255; v[2, 2:m-1] = 238; v[1:m, 1] = 244; v[m-1, 1:m] = 138; v[m-2, 2:m-1] = 188; v[1:m, m-1] = 168; v[0] = v[m] = v[:, 0] = v[:, m] = 46
    a = np.dstack([v]*3+[np.full((n, n), 255)]).astype(np.uint8)
    for y, x in ((0, 0), (0, m), (m, 0), (m, m)): a[y, x] = 0
    for y, x in ((1, 1), (1, m-1), (m-1, 1), (m-1, m-1)): a[y, x, :3] = 46
    Image.fromarray(a).save(OUT/"frame_button.png")

def cloud():
    """A thought. Its edge is a row of bumps ten pixels long, laid end to end rather than stretched, so a cloud is
    only ever a whole number of tens across. Musing.cs keeps to that."""
    def finish(m, name):
        m = np.pad(m, 1); n, w = m.shape; edge = m & ~(m[np.clip(np.arange(n)-1, 0, n-1)] & m[np.clip(np.arange(n)+1, 0, n-1)] & m[:, np.clip(np.arange(w)-1, 0, w-1)] & m[:, np.clip(np.arange(w)+1, 0, w-1)])
        a = np.zeros((n, w, 4), np.uint8); a[m] = (250, 246, 236, 255)
        low = m & ~np.roll(m, -2, 0) | m & ~np.roll(m, -3, 0); a[low] = (214, 206, 226, 255); a[edge] = (44, 34, 62, 255)
        Image.fromarray(a[1:-1, 1:-1]).save(OUT/name)
    y, x = np.mgrid[:30, :30]+.5; m = (x > 2) & (x < 28) & (y > 2) & (y < 28)
    for c in (5, 15, 25):
        for e in (5, 25): m |= (x-c)**2+(y-e)**2 <= 25; m |= (x-e)**2+(y-c)**2 <= 25
    for cx, cy, sx, sy in ((5, 5, -1, -1), (25, 5, 1, -1), (5, 25, -1, 1), (25, 25, 1, 1)): m &= ~(((x-cx)*sx > 0) & ((y-cy)*sy > 0) & ((x-cx)**2+(y-cy)**2 > 25))
    finish(m, "thought.png")
    for n, name in ((5, "thought_near.png"), (8, "thought_far.png")):
        y, x = np.mgrid[:n, :n]+.5; finish((x-n/2)**2+(y-n/2)**2 <= (n/2)**2+.2, name)

if __name__ == "__main__": panel(); button(); cloud()
