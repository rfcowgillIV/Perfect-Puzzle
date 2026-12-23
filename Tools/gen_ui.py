#!/usr/bin/env python3
"""
The frame round a panel, and the face of a button.

Both are nine-sliced and drawn at three canvas units to a pixel, which is close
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

if __name__ == "__main__": panel(); button()
