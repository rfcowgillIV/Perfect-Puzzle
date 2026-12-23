#!/usr/bin/env python3
"""
The cast at 32 pixels to the unit, to stand in the rebuilt rooms.

Sixteen pixels gave a face three or four rows. These have about ten, which is
enough for a brow, eyes with whites in them and a moustache that is a
moustache. Frames are 32 x 40: the extra eight rows are hat.

Same frames as the small sheets, so nothing in the game has to learn anything:
rows are 0 down, 1 left, 2 right, 3 up; four frames each, standing on 0 and 2,
a foot forward on 1 and 3. Each frame is its own file, named row then column.

Light comes from the upper left. Highlights lean warm and shadows lean blue,
because the rooms do.

    python3 Tools/gen_cast_hd.py
"""
from pathlib import Path
import numpy as np
from PIL import Image

OUT = Path(__file__).resolve().parent.parent / "Assets/_Project/Art/Rooms/Cast"
W, H = 32, 40
def ramp(*h): return [tuple(int(x[i:i+2], 16) for i in (0, 2, 4)) for x in h]

INK = (26, 20, 34)
SKIN = ramp("a8624e", "cf8a68", "efb48c", "ffd3ac")
HAT = ramp("33201f", "523329", "744a35", "986646", "b9855c")
COAT = ramp("2c2347", "42356a", "5b4b8b", "7a69ac", "9c8ccb")
DARK = ramp("1c1a28", "2c2938", "403c4e", "57536a")
SHOE = ramp("20140f", "3a241a", "5b3a28")
WHITE = ramp("9aa0bd", "cfd3e2", "f4f1ea")
HAIR = ramp("2a1a18", "46291f", "6a4029")
RED = ramp("5c1220", "8f1f28", "c23a32", "e2604a", "f79274")
BLUE = ramp("1f2a4c", "2f4170", "455d96", "6480b8")
GOLD = ramp("7a4a1a", "b87d28", "e8b440", "ffdf7e")
WOOD = ramp("4a2c1c", "7a4c2e", "a8744a")
GINGER = ramp("6e2a16", "a4461e", "d06a2c", "ee9548")
KNIT = ramp("8f8478", "c4b8a4", "e8dfcc", "faf5e8")

class Canvas:
    def __init__(s): s.rgb = np.zeros((H, W, 3), np.uint8); s.a = np.zeros((H, W), bool); s.yy, s.xx = np.mgrid[0:H, 0:W]
    def put(s, m, c): s.rgb[m] = c; s.a |= m
    def px(s, pts, c):
        for x, y in pts:
            if 0 <= x < W and 0 <= y < H: s.rgb[y, x] = c; s.a[y, x] = True
    def row(s, y, x0, x1, c): s.px([(x, y) for x in range(x0, x1+1)], c)
    def rows(s, y, spans, pal, lit=-1):
        """Stacked spans, shaded across: light on the left, shadow on the right."""
        n = len(pal)
        for k, (x0, x1) in enumerate(spans):
            w = x1-x0+1
            for x in range(x0, x1+1):
                f = (x-x0)/max(1, w-1); v = n-1-int(f*(n-.01)) if lit < 0 else lit
                v = n-2 if f < .12 and n > 3 else (n-1 if .12 <= f < .34 else n-2 if f < .62 else n-3 if f < .86 else max(0, n-4)) if n >= 4 else (n-1 if f < .4 else n-2 if f < .8 else 0)
                s.px([(x, y+k)], pal[max(0, min(n-1, v))])
    def outline(s):
        """Ink round the silhouette, tinted by whatever it is next to."""
        a = s.a; p = np.pad(a, 1); near = (p[:-2, 1:-1] | p[2:, 1:-1] | p[1:-1, :-2] | p[1:-1, 2:]) & ~a
        for y, x in zip(*np.nonzero(near)):
            c = [s.rgb[y+dy, x+dx] for dy, dx in ((-1, 0), (1, 0), (0, -1), (0, 1)) if 0 <= y+dy < H and 0 <= x+dx < W and a[y+dy, x+dx]]
            s.rgb[y, x] = np.array(INK)*.72+np.mean(c, 0)*.16
        s.a = a | near
    def image(s): s.outline(); return Image.fromarray(np.dstack([s.rgb, s.a.astype(np.uint8)*255]))

STEP = (0, 1, 0, -1)

# ---------------------------------------------------------------- the detective
def legs_front(c, y, step, pal, shoe, l=12, r=17, w=3):
    for side, x in ((1, l), (-1, r)):
        up = 2 if step == -side else 0; fwd = 1 if step == side else 0
        for k in range(37-y-up): c.row(y+k, x, x+w, pal[2 if k < 1 else 1]); c.px([(x, y+k)], pal[2]); c.px([(x+w, y+k)], pal[0])
        yy = 37-up+fwd*0
        c.row(yy, x-(side > 0), x+w+(side < 0), shoe[1]); c.row(yy+1, x-(side > 0), x+w+(side < 0), shoe[0]); c.px([(x, yy)], shoe[2])

def fedora(c, y, back=False):
    c.rows(y, [(12, 19), (11, 20), (10, 21), (10, 21), (10, 21)], HAT)
    c.px([(15, y), (16, y), (15, y+1), (16, y+1)], HAT[1])                                     # the pinch
    c.row(y+4, 10, 21, DARK[1]); c.row(y+5, 10, 21, DARK[0]); c.px([(11, y+4), (12, y+4)], DARK[3])   # band
    if not back: c.px([(19, y+4), (19, y+3), (20, y+2)], GOLD[2])                              # a feather
    c.rows(y+6, [(6, 25), (5, 26)], HAT); c.row(y+8, 7, 24, HAT[0]); c.px([(6, y+6), (7, y+6), (8, y+6)], HAT[4])

def detective(face, f):
    c = Canvas(); st = STEP[f]; b = 1 if st else 0            # he dips as a foot lands
    if face in ("down", "up"):
        legs_front(c, 31, st, DARK, SHOE)
        y = 18+b
        c.rows(y, [(11, 20), (9, 22), (8, 23), (8, 23), (9, 22), (9, 22), (9, 22), (9, 22), (8, 23), (8, 23), (8, 23), (8, 23), (7, 24), (7, 24)], COAT)
        for k in range(8, 14): c.px([(12, y+k), (19, y+k)], COAT[1])                           # skirt folds
        c.row(y+7, 9, 22, HAT[1]); c.row(y+8, 9, 22, HAT[0])                                   # belt
        for sx, sw in ((-1, st), (1, -st)):                                                    # arms
            x = 6 if sx < 0 else 23; dy = 1 if sw > 0 else 0
            for k in range(9): c.row(y+2+k+dy, x, x+2, COAT[3 if sx < 0 else 1]); c.px([(x if sx < 0 else x+2, y+2+k+dy)], COAT[4 if sx < 0 else 0])
            c.row(y+10+dy, x, x+2, COAT[1]); c.row(y+11+dy, x, x+2, SKIN[2 if sx < 0 else 1]); c.row(y+12+dy, x, x+1 if sx < 0 else x+2, SKIN[1 if sx < 0 else 0])
        if face == "down":
            c.rows(y-1, [(13, 18), (13, 18), (14, 17), (14, 17)], WHITE)
            c.px([(15, y), (16, y), (15, y+1), (16, y+1), (15, y+2), (16, y+2), (15, y+3), (16, y+3), (15, y+4)], RED[1]); c.px([(15, y)], RED[2])
            for k in range(6): c.px([(12+k//2, y+k), (13+k//2, y+k)] if k < 5 else [(15, y+k)], COAT[4]); c.px([(19-k//2, y+k), (18-k//2, y+k)] if k < 5 else [(16, y+k)], COAT[1])
            for k in (6, 10, 12): c.px([(16, y+k)], GOLD[2])
            for k in range(6, 14): c.px([(15, y+k)], COAT[0])
            c.row(y+7, 14, 17, GOLD[1]); c.px([(15, y+7), (16, y+8)], GOLD[3]); c.px([(14, y+8), (17, y+8)], GOLD[0])
            y = 9+b                                                                             # head
            c.rows(y, [(10, 21), (10, 21), (9, 22), (9, 22), (9, 22), (10, 21), (10, 21), (11, 20), (13, 18)], SKIN)
            c.row(y, 10, 21, SKIN[0]); c.row(y+1, 11, 20, SKIN[1])                              # shade under the brim
            for k in range(1, 5): c.px([(9, y+k), (10, y+k)], HAIR[1]); c.px([(22, y+k), (21, y+k)], HAIR[0])
            c.row(y+1, 11, 13, HAIR[1]); c.row(y+1, 18, 20, HAIR[1])                            # brows
            for x in (12, 18): c.px([(x, y+3), (x+1, y+3), (x, y+4), (x+1, y+4)], INK); c.px([(x, y+3)], (255, 255, 255)); c.px([(x-1 if x == 12 else x+2, y+3), (x-1 if x == 12 else x+2, y+4)], WHITE[1])
            c.px([(15, y+4), (15, y+5), (16, y+5)], SKIN[1]); c.px([(14, y+4)], SKIN[3])
            c.row(y+6, 12, 19, HAIR[1]); c.px([(11, y+6), (20, y+6), (11, y+7), (20, y+7)], HAIR[0]); c.px([(13, y+6), (14, y+6), (17, y+6)], HAIR[2]); c.row(y+7, 14, 17, SKIN[1])
        else:
            c.rows(y-1, [(12, 19), (12, 19)], COAT); c.row(y+1, 12, 19, COAT[1])                # turned-up collar
            for k in range(3, 14): c.px([(16, y+k)], COAT[0 if k > 8 else 1])
            y = 9+b; c.rows(y, [(9, 22), (9, 22), (9, 22), (9, 22), (10, 21), (10, 21), (11, 20), (12, 19)], HAIR+[HAIR[2]])
            for x in (11, 14, 18): c.px([(x, y+2), (x, y+3), (x, y+4)], HAIR[2])
            c.row(y+7, 13, 18, SKIN[1])
        fedora(c, 1+b, face == "up")
    else:                                                                                       # facing right
        for side, x in ((-1, 13), (1, 15)):
            dx = side*st*3; pal = DARK if side > 0 else [DARK[0], DARK[0], DARK[1], DARK[1]]
            for k in range(6): q = int(round(dx*k/6)); c.row(31+k, x+q-1, x+q+2, pal[1]); c.px([(x+q-1, 31+k)], pal[2])
            up = 1 if dx < 0 else 0; c.row(37-up, x+dx-1, x+dx+4, SHOE[1]); c.row(38-up, x+dx-1, x+dx+4, SHOE[0]); c.px([(x+dx+2, 37-up)], SHOE[2])
        y = 18+b
        c.rows(y, [(12, 19), (11, 20), (11, 21), (11, 21), (11, 21), (11, 21), (11, 20), (11, 20), (10, 21), (10, 21), (10, 21), (9, 22), (9, 22), (9, 22)], COAT)
        c.row(y+7, 11, 20, HAT[1]); c.row(y+8, 11, 20, HAT[0]); c.px([(20, y+7), (20, y+8)], GOLD[2])
        for k in range(1, 14): c.px([(20 if k < 8 else 21, y+k)], COAT[1])
        c.px([(17, y), (18, y), (18, y+1), (19, y+1)], WHITE[2]); c.px([(19, y+2), (19, y+3)], RED[2])
        s = st*2
        for k in range(9): q = int(round(s*k/8)); c.row(y+2+k, 13+q, 16+q, COAT[2]); c.px([(13+q, y+2+k)], COAT[3]); c.px([(16+q, y+2+k)], COAT[0])
        c.row(y+10, 13+s, 16+s, COAT[1]); c.row(y+11, 14+s, 16+s, SKIN[2]); c.row(y+12, 14+s, 16+s, SKIN[1])
        y = 9+b
        c.rows(y, [(10, 20), (10, 21), (10, 21), (10, 21), (10, 22), (10, 22), (11, 21), (12, 20), (14, 19)], SKIN)
        c.row(y, 10, 20, SKIN[0]); c.row(y+1, 13, 21, SKIN[1])
        for k in range(1, 7): c.row(y+k, 9 if k < 6 else 10, 13 if k < 3 else 12, HAIR[1]); c.px([(9 if k < 6 else 10, y+k)], HAIR[2])
        c.px([(14, y+3), (14, y+4)], SKIN[1]); c.px([(13, y+3), (13, y+4)], SKIN[2]); c.row(y+1, 18, 20, HAIR[1])
        c.px([(18, y+3), (19, y+3), (18, y+4), (19, y+4)], INK); c.px([(18, y+3)], (255, 255, 255)); c.px([(20, y+3)], WHITE[1])
        c.px([(22, y+4), (22, y+5)], SKIN[3]); c.row(y+6, 17, 22, HAIR[1]); c.px([(18, y+6), (19, y+6)], HAIR[2]); c.px([(16, y+7), (17, y+7)], HAIR[0])
        y = 1+b                                                                                 # side-on hat: brim shorter than it was
        c.rows(y, [(12, 18), (11, 19), (10, 20), (10, 20), (10, 20)], HAT); c.px([(14, y), (15, y), (16, y)], HAT[1])
        c.row(y+4, 10, 20, DARK[1]); c.row(y+5, 10, 20, DARK[0]); c.px([(11, y+4), (12, y+4)], DARK[3]); c.px([(12, y+3), (11, y+2)], GOLD[2])
        c.rows(y+6, [(7, 24), (8, 25)], HAT); c.row(y+8, 10, 22, HAT[0])
    return c.image()

# ---------------------------------------------------------------- Gola Goalsworth
def flag(c, x, y, sway, flip=1):
    for k in range(27): c.px([(x, y+k)], WOOD[1]); c.px([(x+1, y+k)], WOOD[2] if k % 5 else WOOD[0])
    c.px([(x, y-1), (x+1, y-1)], GOLD[3])
    for k in range(8):
        w = 8-abs(k-3)*2 if k != 3 else 8; w = max(1, w)
        for j in range(w): xx = x+1+flip*(j+1) if flip > 0 else x-1-j; c.px([(xx, y+1+k+(1 if (j+sway) % 5 > 2 else 0))], GOLD[3 if k < 2 else 2 if k < 5 else 1])

def bobble(c, y, side=False):
    """A woolly hat: ribbed cuff and a gold pompom."""
    x0 = 0 if not side else -1
    c.rows(y, [(13+x0, 17+x0), (12+x0, 18+x0), (12+x0, 18+x0)], GOLD); c.px([(13+x0, y), (15+x0, y+1), (17+x0, y+1), (14+x0, y+2)], GOLD[1])
    c.rows(y+3, [(11+x0, 19+x0), (9+x0, 21+x0), (8+x0, 22+x0), (7+x0, 23+x0), (7+x0, 23+x0)], RED)
    for x in range(10+x0, 22+x0, 3): c.px([(x, y+5), (x, y+6), (x, y+7)], RED[1])
    c.rows(y+8, [(6+x0, 24+x0), (6+x0, 24+x0)], RED)
    for x in range(7+x0, 25+x0, 2): c.px([(x, y+8), (x, y+9)], RED[0])

def hoops(c, y, spans):
    """A plain red jumper with one gold band, like a team he made up."""
    for k, sp in enumerate(spans):
        c.rows(y+k, [sp], GOLD if k in (7, 8) else RED)
        if k > 9: c.px([(x, y+k) for x in range(sp[0]+1, sp[1], 2)], RED[1])      # ribbed hem

def gola(face, f):
    """
    He is his flag: a goal you can see from anywhere. A travelling supporter,
    ginger beard, red jumper, woolly hat, whistle.
    """
    c = Canvas(); st = STEP[f]; b = 1 if st else 0; sway = f*2
    if face in ("down", "up"):
        legs_front(c, 32, st, DARK, SHOE, l=9, r=16, w=4)
        y = 19+b; flag(c, 26, 4+b, sway) if face == "down" else flag(c, 4, 4+b, sway, -1)
        hoops(c, y, [(9, 20), (7, 22), (6, 23), (5, 24), (5, 24), (5, 24), (5, 24), (5, 24), (5, 24), (5, 24), (6, 23), (6, 23), (6, 23)])
        c.rows(y+13, [(7, 22)], DARK)
        for sx in (-1, 1):
            x = 3 if sx < 0 else 23
            for k in range(6): c.row(y+3+k, x, x+2, (GOLD[2 if sx < 0 else 1] if k == 5 else RED[3 if sx < 0 else 1]))
            c.row(y+9, x, x+2, SKIN[2]); c.row(y+10, x, x+2, SKIN[1])
        y = 11+b
        if face == "down":
            c.rows(y, [(8, 21), (7, 22), (7, 22), (7, 22), (7, 22), (7, 22), (8, 21)], SKIN); c.row(y, 8, 21, SKIN[1])
            c.px([(6, y+3), (23, y+3)], SKIN[1])
            c.row(y+1, 9, 12, GINGER[1]); c.row(y+1, 17, 20, GINGER[1])
            for x in (10, 18): c.px([(x, y+2), (x+1, y+2), (x, y+3), (x+1, y+3)], INK); c.px([(x, y+2)], (255, 255, 255)); c.px([(x-1 if x == 10 else x+2, y+2)], WHITE[2]); c.px([(x-1 if x == 10 else x+2, y+3)], WHITE[1])
            c.px([(14, y+3), (15, y+3)], SKIN[3]); c.px([(14, y+4), (15, y+4)], (232, 138, 112)); c.px([(8, y+4), (9, y+4), (20, y+4), (21, y+4)], (240, 146, 122))
            c.rows(y+5, [(7, 22), (7, 22), (7, 22), (8, 21), (8, 21), (9, 20), (10, 19), (12, 17)], GINGER)                  # the beard
            for k, (x0, x1) in enumerate(((9, 9), (12, 12), (17, 17), (20, 20))): c.px([(x0, y+7), (x0, y+8), (x1, y+10)], GINGER[1])
            c.row(y+5, 11, 18, GINGER[3]); c.px([(14, y+5), (15, y+5)], GINGER[2]); c.row(y+7, 13, 16, SKIN[0])
            for k in range(3): c.px([(12+k, y+12+k), (18-k, y+12+k)], HAT[1])                       # whistle on a cord
            c.px([(15, y+15), (16, y+15), (15, y+16), (16, y+16), (17, y+15)], GOLD[2]); c.px([(15, y+15)], GOLD[3]); c.px([(16, y+16)], GOLD[0])
        else:
            c.rows(y, [(8, 21), (7, 22), (7, 22), (7, 22), (7, 22), (7, 22), (8, 21), (9, 20)], GINGER); c.row(y+7, 10, 19, SKIN[1]); c.px([(6, y+3), (23, y+3)], SKIN[1])
            for x in (10, 14, 18): c.px([(x, y+2), (x, y+3), (x+1, y+5)], GINGER[1])
        bobble(c, 1+b)
    else:
        for side, x in ((-1, 11), (1, 13)):
            dx = side*st*3; pal = DARK if side > 0 else [DARK[0], DARK[0], DARK[1], DARK[1]]
            for k in range(5): q = int(round(dx*k/5)); c.row(32+k, x+q-1, x+q+4, pal[1]); c.px([(x+q-1, 32+k)], pal[2])
            up = 1 if dx < 0 else 0; c.row(37-up, x+dx-1, x+dx+6, SHOE[1]); c.row(38-up, x+dx-1, x+dx+6, SHOE[0])
        y = 19+b; flag(c, 24, 4+b, sway, 1)
        hoops(c, y, [(10, 18), (8, 20), (7, 21), (7, 22), (7, 22), (7, 22), (7, 22), (7, 22), (7, 22), (7, 22), (7, 21), (8, 21), (8, 21)]); c.rows(y+13, [(9, 20)], DARK)
        for k in range(5): c.row(y+3+k, 13+k, 17+k, RED[3]); c.px([(17+k, y+3+k)], RED[1]); c.px([(13+k, y+2+k)], RED[1])
        c.row(y+7, 19, 22, GOLD[2]); c.row(y+8, 21, 24, SKIN[2]); c.row(y+9, 22, 24, SKIN[1])
        y = 11+b; c.rows(y, [(8, 20), (8, 21), (8, 21), (8, 21), (8, 22), (8, 21), (9, 21)], SKIN); c.row(y, 8, 20, SKIN[1])
        for k in range(0, 5): c.row(y+k, 7, 11 if k < 3 else 10, GINGER[1]); c.px([(8, y+k)], GINGER[2])
        c.px([(12, y+2), (12, y+3)], SKIN[1]); c.row(y+1, 17, 19, GINGER[1]); c.px([(17, y+2), (18, y+2), (17, y+3), (18, y+3)], INK); c.px([(17, y+2)], (255, 255, 255)); c.px([(19, y+2), (19, y+3)], WHITE[1])
        c.px([(22, y+3), (22, y+4)], SKIN[3])
        c.rows(y+5, [(11, 22), (10, 22), (10, 22), (11, 21), (12, 20), (13, 18)], GINGER); c.row(y+5, 17, 22, GINGER[3]); c.row(y+7, 19, 21, SKIN[0]); c.px([(13, y+7), (15, y+8), (14, y+6)], GINGER[1])
        bobble(c, 1+b, True)
    return c.image()

# ---------------------------------------------------------------- the rest of the cast
NAVY = ramp("151a36", "232c55", "35427a", "4d5fa0", "7485c0")
MOSS = ramp("16301f", "24502f", "3a7444", "589a5c", "8cc383")
PLUM = ramp("38163a", "5a2556", "813a77", "a7579a", "cf86c0")
BLACK = ramp("15111c", "241d2f", "372d46", "4e4162", "6c5c84")
TEAL = ramp("0f2f35", "18484e", "25686c", "3b8c8b", "6cb8b0")
OLIVE = ramp("26291a", "3b4027", "565c39", "757c50", "9ba372")
CHALK = ramp("8f98a8", "bcc4cf", "e2e6ea", "ffffff")
BLOND = ramp("7a4e22", "ad7a34", "dcaa54", "f5d58a")
AUBURN = ramp("4a1018", "7a1d26", "ab3034", "d6564a")
LENS = ramp("5f97b5", "9fd0e2", "dcf5fb")

def face_front(c, y, brow, x0=9, x1=22, blush=True, eyes=(12, 18), lash=False):
    """Skin, brows, eyes with whites in them, a nose. y is the top row."""
    c.rows(y, [(x0+1, x1-1), (x0, x1), (x0, x1), (x0, x1), (x0, x1), (x0+1, x1-1), (x0+1, x1-1), (x0+2, x1-2), (x0+4, x1-4)], SKIN)
    c.row(y, x0+1, x1-1, SKIN[1])
    for e in eyes:
        c.row(y+1, e-1, e+1, brow); c.px([(e, y+3), (e+1, y+3), (e, y+4), (e+1, y+4)], INK); c.px([(e, y+3)], (255, 255, 255))
        out = e-1 if e < 16 else e+2; c.px([(out, y+3)], WHITE[2]); c.px([(out, y+4)], WHITE[1])
        if lash: c.px([(out, y+2)], INK)
    c.px([(15, y+4)], SKIN[3]); c.px([(16, y+5)], SKIN[1])
    if blush: c.px([(x0+1, y+5), (x0+2, y+5), (x1-2, y+5), (x1-1, y+5)], (240, 146, 122))

def face_side(c, y, brow, lash=False):
    c.rows(y, [(11, 20), (11, 21), (11, 21), (11, 21), (11, 22), (11, 21), (12, 21), (13, 20), (15, 19)], SKIN); c.row(y, 11, 20, SKIN[1])
    c.row(y+1, 18, 20, brow); c.px([(18, y+3), (19, y+3), (18, y+4), (19, y+4)], INK); c.px([(18, y+3)], (255, 255, 255)); c.px([(20, y+3), (20, y+4)], WHITE[1])
    if lash: c.px([(17, y+2)], INK)
    c.px([(22, y+4)], SKIN[3]); c.px([(14, y+3), (14, y+4)], SKIN[1])

def arms_front(c, y, st, pal, hand, x=(6, 23), w=3, n=9, cuff=None):
    for i, (ax, sw) in enumerate(((x[0], st), (x[1], -st))):
        dy = 1 if sw > 0 else 0
        for k in range(n): c.row(y+k+dy, ax, ax+w-1, pal[3 if i == 0 else 1]); c.px([(ax if i == 0 else ax+w-1, y+k+dy)], pal[4 if i == 0 else 0])
        c.row(y+n-1+dy, ax, ax+w-1, cuff if cuff else pal[1]); c.row(y+n+dy, ax, ax+w-1, hand[2 if i == 0 else 1]); c.row(y+n+1+dy, ax, ax+w-2, hand[1])

def arm_side(c, y, s, pal, hand, x=13, n=9, cuff=None):
    for k in range(n): q = int(round(s*k/(n-1))); c.row(y+k, x+q, x+3+q, pal[2]); c.px([(x+q, y+k)], pal[3]); c.px([(x+3+q, y+k)], pal[0])
    c.row(y+n-1, x+s, x+3+s, cuff if cuff else pal[1]); c.row(y+n, x+1+s, x+3+s, hand[2]); c.row(y+n+1, x+1+s, x+3+s, hand[1])

def legs_side(c, y, st, pal, shoe, a=13, b=15, w=3):
    for side, x in ((-1, a), (1, b)):
        dx = side*st*3; q_ = pal if side > 0 else [pal[0], pal[0], pal[1], pal[1]]; n = 37-y
        for k in range(n): q = int(round(dx*k/max(1, n))); c.row(y+k, x+q-1, x+q-1+w, q_[1]); c.px([(x+q-1, y+k)], q_[2])
        up = 1 if dx < 0 else 0; c.row(37-up, x+dx-1, x+dx+w+1, shoe[1]); c.row(38-up, x+dx-1, x+dx+w+1, shoe[0]); c.px([(x+dx+w-1, 37-up)], shoe[2])

def captain(face, f):
    """Everything about him is upright, including the ruler."""
    c = Canvas(); st = STEP[f]; b = 1 if st else 0
    def cap(y, side=False):
        d = 1 if side else 0
        c.rows(y, [(11, 20), (9, 22), (8, 23), (9, 22)], NAVY); c.row(y+4, 9, 22, GOLD[2]); c.row(y+5, 9, 22, GOLD[1]); c.px([(10, y+4), (11, y+4)], GOLD[3])
        if side: c.row(y+6, 17, 25, INK); c.row(y+7, 19, 25, BLACK[1]); c.px([(20, y+2), (21, y+2), (20, y+3)], GOLD[3])
        elif face == "down": c.row(y+6, 9, 22, INK); c.row(y+7, 10, 21, BLACK[1]); c.px([(12, y+6), (13, y+6)], BLACK[4]); c.px([(15, y+1), (16, y+1), (14, y+2), (15, y+2), (16, y+2), (17, y+2), (15, y+3), (16, y+3)], GOLD[2]); c.px([(15, y+1), (14, y+2)], GOLD[3])
    def rule(x, y, n=30):
        for k in range(n): c.px([(x, y+k)], (236, 214, 158)); c.px([(x+1, y+k)], (196, 164, 104)); c.px([(x, y+k)], INK) if k % 4 == 1 else None
    if face in ("down", "up"):
        legs_front(c, 31, st, NAVY, SHOE); y = 17+b
        for lx in (12, 20): c.px([(lx, y+k) for k in range(15, 19)], RED[2])                      # a stripe down the trouser
        c.rows(y, [(11, 20), (9, 22), (9, 22), (9, 22), (9, 22), (10, 21), (10, 21), (10, 21), (10, 21), (9, 22), (9, 22), (9, 22), (9, 22), (9, 22), (9, 22)], NAVY)
        arms_front(c, y+2, st, NAVY, WHITE+[WHITE[2]], cuff=GOLD[1])
        for x0 in (6, 21): c.row(y, x0, x0+4, GOLD[2]); c.row(y+1, x0, x0+4, GOLD[1]); c.px([(x0+k, y+2) for k in (0, 2, 4)], GOLD[0]); c.px([(x0, y), (x0+1, y)], GOLD[3])
        c.row(y+8, 10, 21, WHITE[2]); c.row(y+9, 10, 21, WHITE[0])
        if face == "down":
            c.row(y, 13, 18, GOLD[1])
            for k in range(1, 8, 2): c.px([(13, y+k), (18, y+k)], GOLD[2]); c.row(y+k, 14, 17, GOLD[0])
            c.px([(15, y+8), (16, y+8), (15, y+9), (16, y+9)], GOLD[2]); c.px([(15, y+8)], GOLD[3])
            for x, r in ((11, RED[2]), (12, GOLD[2]), (11, GOLD[2])): c.px([(x, y+4)], r)
            face_front(c, 9+b, WHITE[0], blush=True)
            for k in range(1, 4): c.px([(9, 9+b+k), (22, 9+b+k)], WHITE[1])
            y2 = 14+b; c.row(y2, 10, 21, WHITE[2]); c.row(y2+1, 9, 22, WHITE[2]); c.row(y2+2, 9, 12, WHITE[1]); c.row(y2+2, 19, 22, WHITE[1]); c.px([(8, y2), (23, y2), (8, y2+1), (23, y2+1)], WHITE[1]); c.row(y2+2, 13, 18, SKIN[1]); c.px([(15, y2), (16, y2)], WHITE[1])
        else:
            c.px([(15, y+k) for k in range(1, 15)], NAVY[1]); y2 = 9+b
            c.rows(y2, [(10, 21), (10, 21), (10, 21), (10, 21), (11, 20), (11, 20), (12, 19)], [WHITE[0], WHITE[1], WHITE[1], WHITE[2]]); c.row(y2+6, 12, 19, SKIN[1]); c.row(y2+7, 13, 18, SKIN[1])
        cap(1+b); rule(28 if face == "down" else 2, 4+b)
        c.px([(25, 28+b), (26, 28+b), (27, 28+b), (25, 27+b), (26, 27+b), (27, 27+b)] if face == "down" else [(5, 28+b), (4, 28+b), (5, 27+b), (4, 27+b)], WHITE[2])
    else:
        rule(25, 3+b); legs_side(c, 31, st, NAVY, SHOE); y = 17+b
        c.rows(y, [(12, 19), (11, 20), (11, 21), (11, 21), (11, 21), (11, 20), (11, 20), (11, 20), (11, 20), (10, 21), (10, 21), (10, 21), (10, 21), (10, 21)], NAVY)
        c.row(y+8, 11, 20, WHITE[2]); c.row(y+9, 11, 20, WHITE[0]); c.px([(20, y+8), (20, y+9)], GOLD[2])
        for k in range(1, 8, 2): c.px([(20, y+k)], GOLD[2])
        for k in range(7): c.row(y+3+k, 14+k, 17+k, NAVY[3]); c.px([(17+k, y+3+k)], NAVY[1])
        c.row(y+9, 21, 24, GOLD[1]); c.row(y+10, 23, 26, WHITE[2]); c.row(y+11, 23, 26, WHITE[1])
        c.row(y, 11, 17, GOLD[2]); c.row(y+1, 11, 17, GOLD[1]); c.px([(12, y+2), (14, y+2), (16, y+2)], GOLD[0])
        face_side(c, 9+b, WHITE[0]); y2 = 9+b
        for k in range(0, 6): c.row(y2+k, 10, 12, WHITE[1])
        c.row(y2+6, 17, 23, WHITE[2]); c.row(y2+7, 16, 23, WHITE[1]); c.px([(24, y2+5), (24, y2+6)], WHITE[2]); cap(1+b, True)
    return c.image()

def lens(c, x, y, flip=False):
    """A magnifying glass, 9 across."""
    for (dx, dy) in [(a, b) for a in range(9) for b in range(9)]:
        r = ((dx-4)**2+(dy-4)**2)**.5
        if r < 4.6: c.px([(x+dx, y+dy)], GOLD[2 if dx+dy < 8 else 1] if r > 3.2 else LENS[2 if dx+dy < 6 else 1])
    c.px([(x+2, y+3), (x+3, y+2)], (255, 255, 255))
    hx = x+1 if flip else x+7
    for k in range(6): c.px([(hx+(-k//3 if flip else k//3), y+8+k), (hx+(-k//3 if flip else k//3)+1, y+8+k)], WOOD[2 if k % 2 else 1])

def twin(coat, hair, lady):
    def draw(face, f):
        c = Canvas(); st = STEP[f]; b = 1 if st else 0; y = 19+b
        if face in ("down", "up"):
            legs_front(c, 31, st, DARK if not lady else [PLUM[0], PLUM[0], BLACK[3], BLACK[4]], SHOE)
            body = [(11, 20), (9, 22), (9, 22), (9, 22), (10, 21), (10, 21), (10, 21), (9, 22), (9, 22)]+([(8, 23), (8, 23), (7, 24), (7, 24), (6, 25)] if lady else [(9, 22), (9, 22), (9, 22), (9, 22)])
            c.rows(y, body, coat)
            if lady:
                for x in (10, 14, 18, 22): c.px([(x, y+k) for k in range(9, 14)], coat[1])
                c.row(y+13, 7, 24, coat[4])
            arms_front(c, y+2, st, coat, SKIN, n=8, cuff=WHITE[1])
            c.row(y+6, 10, 21, GOLD[1] if lady else HAT[1]); c.px([(15, y+6), (16, y+6)], GOLD[3])
            if face == "down":
                if lady: c.row(y, 11, 20, WHITE[2]); c.row(y+1, 12, 19, WHITE[1]); c.px([(14, y+1), (15, y+1), (16, y+1), (17, y+1), (13, y+2), (14, y+2), (17, y+2), (18, y+2)], RED[2]); c.px([(15, y+2), (16, y+2)], RED[3])
                else:
                    c.row(y-1, 11, 20, GOLD[1]); c.row(y, 10, 21, GOLD[2]); c.row(y+1, 11, 15, GOLD[2])                                  # a mustard scarf
                    for k in range(2, 6): c.px([(12, y+k), (13, y+k), (14, y+k)], GOLD[1 if k % 2 else 2])
                    for k in (3, 8, 10): c.px([(16, y+k)], GOLD[3])
                    c.px([(11, y+9), (12, y+9), (13, y+9), (18, y+9), (19, y+9), (20, y+9)], coat[1])
                face_front(c, 10+b, hair[0], lash=lady); c.row(17+b, 14, 17, (176, 74, 70)); c.px([(13, 16+b), (18, 16+b)], SKIN[1])
                h = 3+b
                if lady:                                                                          # a bob, and a bow
                    c.rows(h, [(12, 19), (10, 21), (9, 22), (8, 23), (8, 23), (8, 23), (8, 23)], hair); c.row(h+7, 8, 13, hair[2]); c.row(h+7, 17, 23, hair[1]); c.row(h+8, 8, 11, hair[2])
                    for k in range(7, 16): c.px([(8, h+k), (9, h+k)], hair[2]); c.px([(22, h+k), (23, h+k)], hair[0])
                    c.px([(7, h+13), (7, h+14), (24, h+13), (24, h+14), (10, h+15), (21, h+15)], hair[1])
                    for (x, y_) in ((19, 1), (20, 0), (21, 1), (19, 2), (21, 2), (23, 1), (24, 0), (25, 1), (23, 2), (25, 2), (24, 2), (20, 2), (24, 1), (20, 1)): c.px([(x, h+y_)], RED[2])
                    c.px([(22, h+1), (22, h+2)], RED[3])
                else:                                                                             # curls
                    c.rows(h, [(11, 20), (9, 22), (8, 23), (8, 23), (8, 23), (8, 23), (8, 23)], hair)
                    for (x, y_) in ((10, 0), (13, -1), (17, -1), (21, 0), (7, 3), (24, 3), (7, 6), (24, 6)): c.px([(x, h+y_), (x, h+y_+1)], hair[1])
                    for (x, y_) in ((10, 2), (13, 1), (16, 2), (12, 4), (18, 3)): c.px([(x, h+y_), (x+1, h+y_)], hair[2])
                    for x in (9, 12, 16, 20): c.px([(x, h+7), (x+1, h+7), (x, h+8)], hair[1])
                    for k in range(7, 11): c.px([(8, h+k)], hair[1]); c.px([(23, h+k)], hair[0])
                lens(c, 23 if not lady else 0, 13+b, lady)
            else:
                h = 3+b; n = 16 if lady else 13
                c.rows(h, [(11, 20), (9, 22), (8, 23)]+[(8, 23)]*(n-5)+[(9, 22), (10, 21)], hair+[hair[-1]])
                for x in (11, 15, 19): c.px([(x, h+k) for k in range(3, n-2, 2)], hair[1])
                if lady:
                    for x in (6, 7, 8, 9): c.px([(x, h+1), (x, h+2)], RED[2])
                    c.px([(7, h), (8, h+3)], RED[2])
                else: c.row(y, 10, 21, GOLD[1])
                lens(c, 0 if not lady else 23, 13+b, not lady)
        else:
            legs_side(c, 31, st, DARK if not lady else [PLUM[0], PLUM[0], BLACK[3], BLACK[4]], SHOE)
            c.rows(y, [(12, 19), (11, 20), (11, 20), (11, 20), (11, 20), (11, 20), (11, 20), (11, 21), (10, 21)]+([(9, 22), (9, 22), (8, 23), (8, 23), (7, 24)] if lady else [(10, 21)]*4), coat)
            if lady: c.row(y+13, 8, 23, coat[4]); c.px([(20, y), (20, y+1), (19, y)], RED[2])
            else: c.row(y-1, 12, 19, GOLD[1]); c.row(y, 11, 20, GOLD[2]); c.px([(12, y+1), (11, y+2), (10, y+3), (10, y+4)], GOLD[1])
            c.row(y+6, 11, 20, GOLD[1] if lady else HAT[1])
            face_side(c, 10+b, hair[0], lady); c.px([(20, 17+b), (21, 17+b)], (176, 74, 70)); h = 3+b
            c.rows(h, [(12, 19), (10, 21), (9, 22), (9, 22), (9, 22), (9, 21), (9, 20)], hair)
            for k in range(7, 16 if lady else 12): c.row(h+k, 9, 13 if k < 10 else 12, hair[1]); c.px([(9, h+k)], hair[2])
            if lady: c.px([(11, h), (12, h-1), (13, h), (10, h-1), (9, h), (14, h-1), (12, h+1), (10, h+1), (14, h+1)], RED[2]); c.row(h+7, 17, 21, hair[1])
            else:
                for (x, y_) in ((10, 0), (14, -1), (19, 0), (8, 4), (8, 8), (22, 4)): c.px([(x, h+y_), (x, h+y_+1)], hair[1])
                c.row(h+7, 16, 20, hair[1])
            for k in range(5): c.row(y+3+k, 13+k, 16+k, coat[3]); c.px([(16+k, y+3+k)], coat[1])
            c.row(y+7, 18, 20, WHITE[1]); c.row(y+8, 20, 22, SKIN[2]); lens(c, 21, 14+b)
        return c.image()
    return draw

def misdirection(face, f):
    """A triangle with a fan. The gown does the walking."""
    c = Canvas(); st = STEP[f]; b = 1 if st else 0; y = 18+b; sw = st
    spans = [(12, 19), (11, 20), (11, 20), (12, 19), (12, 19), (11, 20), (10, 21), (9, 22), (8, 23), (7, 24), (6, 25), (6, 25), (5, 26), (4, 27), (4, 27), (3, 28), (3, 28), (3, 28)]
    if face not in ("down", "up"): spans = [(13, 19), (12, 20), (12, 20), (12, 19), (12, 19), (12, 20), (11, 21), (10, 21), (9, 22), (8, 23), (7, 24), (6, 24), (6, 25), (5, 25), (5, 26), (4, 26), (4, 26), (4, 26)]
    spans = [(a+(sw if k > 11 else 0), b_+(sw if k > 11 else 0)) for k, (a, b_) in enumerate(spans)]
    spans = spans[:39-y]
    c.rows(y, spans, BLACK)
    for k, (a_, b_) in enumerate(spans):
        if k > 6:
            for q in range(1, 4): x = int(a_+(b_-a_)*q/4); c.px([(x, y+k)], BLACK[1]); c.px([(x+1, y+k)], BLACK[4 if q < 3 else 2])
    yy = 38; a_, b_ = spans[-1]; c.row(yy-1, a_, b_, GOLD[2]); c.row(yy, a_, b_, GOLD[1]); c.px([(x, yy-1) for x in range(a_, b_, 4)], GOLD[3])
    c.row(y+4, spans[4][0], spans[4][1], GOLD[2]); c.px([(spans[4][0]+1, y+4)], GOLD[3])
    def fan(x, y0, flip):
        import math as m
        for r in range(9):
            for d in range(-66, 67, 4):
                a = m.radians(d); q = x+int(round(m.sin(a)*r))*(1 if not flip else -1); z = y0-int(round(m.cos(a)*r))
                c.px([(q, z)], GOLD[3] if r > 7 else RED[2] if r > 5 else GOLD[2 if (d//12) % 2 else 1])
        c.px([(x, y0), (x, y0+1)], WOOD[0])
    h = 2+b
    if face == "down":
        c.row(y, 12, 19, SKIN[2]); c.row(y+1, 13, 18, SKIN[2]); c.row(y+2, 14, 17, SKIN[1]); c.px([(12, y+1), (19, y+1), (13, y+2), (18, y+2)], GOLD[2])
        c.row(y-1, 13, 18, SKIN[1]); c.px([(14, y), (15, y), (16, y), (17, y)], GOLD[3]); c.px([(15, y+1), (16, y+1)], RED[3])                 # necklace
        face_front(c, 9+b, AUBURN[0], x0=10, x1=21, eyes=(12, 17), lash=True); c.row(16+b, 14, 17, RED[2]); c.px([(18, 15+b)], INK)                # and a beauty spot
        c.rows(h, [(13, 18), (11, 20), (9, 22), (8, 23), (8, 23), (8, 23), (8, 23)], AUBURN)
        for k in range(7, 13): c.px([(8, h+k), (9, h+k)], AUBURN[2]); c.px([(22, h+k), (23, h+k)], AUBURN[0])
        c.px([(8, h+13), (23, h+13)], GOLD[3]); c.row(h+7, 10, 13, AUBURN[2]); c.row(h+7, 18, 21, AUBURN[1]); c.px([(14, h+6), (15, h+6), (16, h+6)], AUBURN[3])
        c.row(h+4, 9, 22, GOLD[2]); c.px([(10, h+4), (15, h+4)], GOLD[3]); c.px([(18, h+3), (18, h+4), (18, h+5)], RED[4])
        for k in range(5): c.px([(20+k//2, h+2-k), (21+k//2, h+2-k)], BLACK[3 if k % 2 else 2])
        for k in range(5): c.row(y+2+k, 20+k//2, 22+k//2, BLACK[2]); c.row(y+2+k, 8+k//3, 10+k//3, BLACK[4])
        c.row(y+7, 9, 11, SKIN[2]); c.row(y+7, 21, 24, SKIN[1]); fan(5+0, y+6, False); c.px([(8, y+6), (9, y+6), (7, y+6)], SKIN[2])
    elif face == "up":
        c.row(y, 12, 19, SKIN[1]); c.row(y+1, 13, 18, SKIN[1]); c.px([(15, y+k) for k in range(2, 9)], BLACK[4])
        c.rows(h, [(13, 18), (11, 20), (9, 22), (8, 23), (8, 23), (8, 23), (8, 23), (8, 23), (8, 23), (9, 22), (9, 22), (10, 21), (12, 19)], AUBURN)
        c.rows(h+4, [(12, 19), (11, 20), (11, 20), (12, 19)], AUBURN[1:]+[AUBURN[3]]); c.row(h+3, 9, 22, GOLD[2]); c.row(h+13, 13, 18, SKIN[1]); c.row(h+14, 13, 18, SKIN[1])
        for k in range(5): c.px([(10-k//2, h+2-k), (11-k//2, h+2-k)], BLACK[3 if k % 2 else 2])
        fan(26, y+6, True); c.px([(23, y+6), (22, y+6)], SKIN[1])
    else:
        c.row(y-1, 14, 18, SKIN[1]); c.row(y, 14, 19, SKIN[2]); c.px([(15, y+1), (17, y+1), (19, y+1)], GOLD[3])
        face_side(c, 9+b, AUBURN[0], True); c.px([(20, 16+b), (21, 16+b)], RED[2]); c.px([(17, 15+b)], INK)
        c.rows(h, [(12, 17), (10, 20), (9, 21), (8, 22), (8, 22), (8, 21), (8, 20)], AUBURN)
        for k in range(7, 12): c.row(h+k, 8, 13 if k < 9 else 12, AUBURN[1]); c.px([(8, h+k)], AUBURN[2])
        c.rows(h+5, [(6, 9), (5, 9), (5, 9), (6, 9)], AUBURN); c.row(h+4, 8, 21, GOLD[2]); c.px([(12, h+13)], GOLD[3])
        for k in range(5): c.px([(11-k//2, h+2-k), (12-k//2, h+2-k)], BLACK[3 if k % 2 else 2])
        for k in range(5): c.row(y+2+k, 14+k, 17+k, BLACK[3])
        c.row(y+6, 20, 22, SKIN[2]); fan(25, y+7, False)
    return c.image()

def dial(face, f):
    """Round. A walking gauge in a bowler hat, and the needle never rests."""
    import math as m
    c = Canvas(); st = STEP[f]; b = 1 if st else 0; cx, cy, R_ = (15.5, 26.5+b, 9.6)
    if face in ("down", "up"): legs_front(c, 33, st, TEAL, SHOE, l=10, r=18, w=3)
    else: legs_side(c, 33, st, TEAL, SHOE, a=12, b=16)
    r = np.hypot(c.xx-cx, c.yy-cy); lit = (c.xx-cx)+(c.yy-cy)
    def disc(R0, pal):
        for lo, hi, i in ((-99, -7, -1), (-7, 0, -2), (0, 7, -3), (7, 99, 0)): c.put((r < R0) & (lit >= lo) & (lit < hi), pal[i])
    side = face not in ("down", "up")
    if not side: arms_front(c, 21+b, st, TEAL, SKIN, x=(3, 26), n=7, cuff=GOLD[1])
    disc(R_, TEAL if face == "up" or side else GOLD)
    if face == "down":
        c.put((r < 8.2), (198, 196, 186)); c.put((r < 7.6), CHALK[2]); c.put((r < 7.6) & (lit < -4), CHALK[3])
        for k in range(9):
            a = m.radians(-210+k*30); c.px([(int(round(cx+6.4*m.cos(a))), int(round(cy+6.4*m.sin(a))))], RED[2] if k > 6 else INK)
        a = m.radians((-150, -95, -60, -110)[f])
        for q in range(6): c.px([(int(round(cx+q*m.cos(a))), int(round(cy+q*m.sin(a))))], RED[2])
        c.px([(15, int(cy)), (16, int(cy)), (15, int(cy)+1), (16, int(cy)+1)], GOLD[1]); c.px([(15, int(cy))], GOLD[3])
        c.row(int(cy)+4, 13, 18, TEAL[1]); c.px([(14, int(cy)+4), (16, int(cy)+4)], CHALK[3])
    elif side:
        q = np.hypot((c.xx-20.5)*2.1, c.yy-cy); c.put((q < 8.6) & (r < R_), GOLD[2]); c.put((q < 7) & (r < R_), CHALK[2]); c.px([(20, int(cy)-k) for k in range(5)], RED[2])
        c.put((np.abs(c.xx-13) < 1) & (r < R_), TEAL[1]); arm_side(c, 21+b, st*2, TEAL, SKIN, x=12, n=7, cuff=GOLD[1])
    else:
        c.put((np.abs(c.xx-15.5) < 1) & (r < R_), TEAL[1]); c.row(int(cy)+1, 8, 23, TEAL[0]); c.px([(14, int(cy)+1), (15, int(cy)+1), (16, int(cy)+1), (17, int(cy)+1)], GOLD[2])
    y = 8+b
    if face == "down":
        c.row(17+b, 12, 19, WHITE[2]); c.px([(13, 18+b), (14, 18+b), (17, 18+b), (18, 18+b)], RED[2]); c.px([(15, 18+b), (16, 18+b)], RED[3])
        face_front(c, y, HAIR[0], eyes=(11, 18)); c.row(y+1, 11, 13, HAIR[1])
        for k in range(0, 5): c.px([(9, y+k)], HAIR[1]); c.px([(22, y+k)], HAIR[0])
        for ex in (10, 17):                                                                       # round spectacles
            for (u, v) in ((0, 1), (1, 1), (2, 1), (3, 1), (-1, 2), (4, 2), (-1, 3), (4, 3), (-1, 4), (4, 4), (0, 5), (1, 5), (2, 5), (3, 5)): c.px([(ex+u, y+v)], GOLD[2])
        c.px([(15, y+3), (16, y+3)], GOLD[1]); c.row(y+6, 13, 18, HAIR[1]); c.px([(12, y+6), (19, y+6), (11, y+5), (20, y+5)], HAIR[1]); c.row(y+7, 14, 17, SKIN[1])
    elif face == "up": c.rows(y, [(9, 22)]*5+[(10, 21), (11, 20), (12, 19)], HAIR+[HAIR[2]]); c.row(y+7, 12, 19, SKIN[1]); c.row(y+8, 12, 19, WHITE[1])
    else:
        face_side(c, y, HAIR[1])
        for k in range(6): c.row(y+k, 10, 13 if k < 3 else 12, HAIR[1]); c.px([(10, y+k)], HAIR[2])
        for (u, v) in ((17, 2), (18, 2), (19, 2), (20, 2), (16, 3), (21, 3), (16, 4), (21, 4), (17, 5), (18, 5), (19, 5), (20, 5), (15, 3), (14, 3), (13, 3)): c.px([(u, y+v)], GOLD[2])
        c.row(y+6, 18, 22, HAIR[1]); c.row(17+b, 13, 18, WHITE[1])
    h = 1+b; c.rows(h, [(12, 19), (11, 20), (10, 21), (10, 21), (10, 21)], BLACK); c.row(h+4, 10, 21, TEAL[2]); c.row(h+5, 10, 21, TEAL[1]); c.rows(h+6, [(7, 24)], BLACK); c.row(h+7, 9, 22, BLACK[0])
    c.px([(19, h+4), (20, h+4), (19, h+3)], GOLD[2]); c.px([(12, h+1), (13, h+1)], BLACK[4])
    return c.image()

def aha(face, f):
    """A thought arriving, with a man under it."""
    import math as m
    c = Canvas(); st = STEP[f]; b = 1 if st else 0; y = 19+b
    def hair(cx, cy, back):
        for k in range(17 if not back else 24):
            a = m.radians(180+k*180/16) if not back else m.radians(150+k*240/23); R_ = 11.5 if k % 2 == 0 else 8.6
            for q in np.linspace(3, R_, 22):
                w = 1.9*(1-q/R_)+.5
                for o in np.linspace(-w, w, 5):
                    px, py = int(round(cx+q*m.cos(a)-o*m.sin(a)*1.0)), int(round(cy+q*m.sin(a)*.86+o*m.cos(a)))
                    if py >= 0: c.px([(px, py)], CHALK[3] if o < 0 and q > 5 else CHALK[2] if q > 4 else CHALK[1])
    if face in ("down", "up"):
        legs_front(c, 31, st, DARK, SHOE)
        c.rows(y, [(11, 20), (9, 22), (9, 22), (9, 22), (10, 21), (10, 21), (10, 21), (10, 21), (9, 22), (9, 22), (9, 22), (9, 22), (9, 22)], OLIVE)
        arms_front(c, y+2, st, OLIVE, SKIN, n=8, cuff=WHITE[1]); c.px([(6, y+6), (7, y+6), (24, y+6), (25, y+6), (6, y+7), (24, y+7)], HAT[2])
        if face == "down":
            c.rows(y, [(13, 18), (13, 18), (13, 18), (14, 17), (14, 17), (14, 17), (15, 16)], WHITE); c.rows(y+3, [(12, 19), (12, 19), (13, 18), (13, 18)], GOLD); c.px([(15, y+k) for k in range(3, 8)], GOLD[0])
            for k in range(6): c.px([(12+k//3, y+k), (19-k//3, y+k)], OLIVE[4 if k % 2 else 3])
            c.px([(12, y), (13, y), (14, y), (17, y), (18, y), (19, y), (13, y+1), (18, y+1), (12, y+1), (19, y+1)], RED[2]); c.px([(15, y), (16, y), (15, y+1), (16, y+1)], RED[3])
            c.px([(11, y+8), (12, y+8), (13, y+8), (18, y+8), (19, y+8), (20, y+8)], OLIVE[1]); c.px([(19, y+7), (20, y+7)], CHALK[3])
            hair(15.5, 11+b, False); face_front(c, 10+b, CHALK[2])
            for k in range(2, 7): c.px([(8, 9+b+k), (9, 9+b+k)], CHALK[2]); c.px([(22, 9+b+k), (23, 9+b+k)], CHALK[0])
            for ex in (11, 17):
                for (u, v) in ((0, 2), (1, 2), (2, 2), (3, 2), (-1, 3), (4, 3), (-1, 4), (4, 4), (0, 5), (1, 5), (2, 5), (3, 5)): c.px([(ex+u, 10+b+v)], GOLD[0] if v < 5 else GOLD[1])
            c.row(9+b, 11, 20, CHALK[3]); c.row(10+b, 10, 12, CHALK[2]); c.row(10+b, 19, 21, CHALK[2]); c.row(16+b, 13, 18, (150, 62, 58)); c.row(16+b, 14, 17, WHITE[2]); c.row(17+b, 14, 17, (176, 74, 70))
        else:
            c.px([(15, y+k) for k in range(1, 13)], OLIVE[1]); hair(15.5, 11+b, True); c.rows(6+b, [(10, 21), (9, 22), (9, 22), (9, 22), (9, 22), (9, 22), (10, 21), (11, 20)], CHALK); c.row(17+b, 13, 18, SKIN[1]); c.row(18+b, 13, 18, SKIN[1])
        c.px([(4, y+12+(1 if st > 0 else 0)), (3, y+11+(1 if st > 0 else 0)), (4, y+11+(1 if st > 0 else 0))], CHALK[3])     # chalk, always
    else:
        legs_side(c, 31, st, DARK, SHOE)
        c.rows(y, [(12, 19), (11, 20), (11, 20), (11, 20), (11, 20), (11, 20), (11, 20), (11, 20), (10, 21), (10, 21), (10, 21), (10, 21), (10, 21)], OLIVE)
        c.px([(19, y), (20, y), (19, y+1), (20, y+1)], RED[2]); c.px([(20, y+2), (20, y+3), (20, y+4)], GOLD[2])
        hair(14.5, 10+b, False); face_side(c, 10+b, CHALK[1])
        for k in range(0, 8): c.row(8+b+k, 8 if k < 6 else 10, 13 if k < 4 else 12, CHALK[2 if k % 2 else 1])
        c.row(9+b, 12, 20, CHALK[3])
        for (u, v) in ((17, 2), (18, 2), (19, 2), (20, 2), (16, 3), (21, 3), (16, 4), (21, 4), (17, 5), (18, 5), (19, 5), (20, 5), (15, 3), (14, 3)): c.px([(u, 10+b+v)], GOLD[0])
        c.px([(20, 17+b), (21, 17+b), (19, 17+b)], (176, 74, 70)); arm_side(c, y+2, st*2, OLIVE, SKIN, n=8, cuff=WHITE[1]); c.px([(17+st*2, y+11), (18+st*2, y+11)], CHALK[3])
    return c.image()

CAST = {"detective": detective, "gola": gola, "captain": captain, "clue": twin(MOSS, HAIR, False),
        "clue_ette": twin(PLUM, BLOND, True), "misdirection": misdirection, "dial": dial, "aha": aha}
if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True); board = Image.new("RGBA", (W*4*len(CAST), H*4), (92, 88, 104, 255))
    for i, (name, draw) in enumerate(CAST.items()):
        for r, face in enumerate(("down", "left", "right", "up")):
            for f in range(4):
                im = draw("right" if face == "left" else face, f)
                if face == "left": im = im.transpose(Image.FLIP_LEFT_RIGHT)
                im.save(OUT/f"cast_{name}_{r}_{f}.png"); board.alpha_composite(im, ((i*4+f)*W, r*H))
    board.save("/tmp/cast.png"); print(f"{len(CAST)} characters, {len(CAST)*16} frames")
