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

CAST = {"detective": detective, "gola": gola}
if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True); board = Image.new("RGBA", (W*4*len(CAST), H*4), (92, 88, 104, 255))
    for i, (name, draw) in enumerate(CAST.items()):
        for r, face in enumerate(("down", "left", "right", "up")):
            for f in range(4):
                im = draw("right" if face == "left" else face, f)
                if face == "left": im = im.transpose(Image.FLIP_LEFT_RIGHT)
                im.save(OUT/f"cast_{name}_{r}_{f}.png"); board.alpha_composite(im, ((i*4+f)*W, r*H))
    board.resize((board.width*5, board.height*5), 0).save("/tmp/cast.png"); print(f"{len(CAST)} characters, {len(CAST)*16} frames")
