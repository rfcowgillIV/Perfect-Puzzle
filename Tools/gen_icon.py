#!/usr/bin/env python3
"""
The app icon: the detective in front of the title screen's moon, with the last
piece in his hand.

Drawn on a 32 x 32 grid, so every size is whole pixels: 512 is sixteen to one,
192 is six, and Apple's 180 is six with one square trimmed off each side, which
is why nothing that matters touches the edge.

    python3 Tools/gen_icon.py
"""
from pathlib import Path
import numpy as np
from PIL import Image
from gen_cast_hd import detective, ramp, SKIN, COAT, INK
OUT = Path(__file__).resolve().parent.parent/"Assets/WebGLTemplates/Responsive"; N = 32
NIGHT = ramp("141a3a", "1b2550", "243267", "2f4382"); MOON = ramp("d8cfa8", "efe8c8", "fbf6e0"); GOLD = ramp("8a5418", "c98a2c", "f0bd4a", "ffe28a")
yy, xx = np.mgrid[0:N, 0:N]; a = np.zeros((N, N, 3), np.uint8); d = np.hypot(xx-14.5, yy-12.8)
band = 3-np.clip((d-9)/5.5+((xx+yy) % 2)*.45, 0, 3)                                      # the sky lightens toward the moon, in dither
for i in range(4): a[np.round(band) == i] = NIGHT[i]
for x, y in ((2, 4), (6, 1), (27, 3), (30, 9), (1, 14), (29, 16), (3, 21), (25, 0), (30, 24)): a[y, x] = (226, 234, 255)    # snow
m = d < 12.2; a[m] = MOON[1]; a[m & (xx+yy < 23)] = MOON[2]; a[m & (xx+yy > 37)] = MOON[0]
for (cx, cy, r) in ((7.5, 7.5, 1.6), (24, 8, 1.3), (25.2, 14, 1.1)): a[np.hypot(xx-cx, yy-cy) < r] = MOON[0]
man = np.array(detective("down", 0)); off, left = 4, 3                                               # head and shoulders, the bottom of him off the edge
for y in range(N-off):
    for x in range(N):
        if man[y, x, 3] and x >= left: a[y+off, x-left] = man[y, x, :3]
# the piece: knobs with proper necks on the top and the right, a socket on the left
p = np.zeros((N, N), bool); X, Y = 18, 21; p[Y:Y+8, X:X+8] = True
p[Y-1, X+3:X+5] = True; p[Y-3:Y-1, X+2:X+6] = True; p[Y+3:Y+5, X+8] = True; p[Y+2:Y+6, X+9:X+11] = True
p[Y+3:Y+5, X] = False; p[Y+2:Y+6, X+1:X+3] = False
q = np.pad(p, 1); edge = (q[:-2, 1:-1] | q[2:, 1:-1] | q[1:-1, :-2] | q[1:-1, 2:]) & ~p; a[edge] = INK
a[p] = GOLD[2]; up = p & ~np.roll(p, 1, 0); left = p & ~np.roll(p, 1, 1); low = p & ~np.roll(p, -1, 0); right = p & ~np.roll(p, -1, 1)
a[low | right] = GOLD[1]; a[up | left] = GOLD[3]; a[Y+1, X+4] = a[Y-2, X+3] = (255, 246, 208)
for x, y, c in ((16, 28, 2), (17, 28, 3), (18, 28, 3), (19, 28, 2), (20, 28, 2), (16, 29, 2), (17, 29, 2), (18, 29, 2), (19, 29, 1), (20, 29, 1), (17, 30, 1), (18, 30, 1)): a[y, x] = SKIN[c]   # his hand under it
im = Image.fromarray(a)
im.resize((512, 512), 0).save(OUT/"icon-512.png"); six = im.resize((192, 192), 0); six.save(OUT/"icon-192.png"); six.crop((6, 6, 186, 186)).save(OUT/"apple-touch-icon.png"); print("three icons")
