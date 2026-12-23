#!/usr/bin/env python3
"""
What the rooms of Cases 2 to 6 are made of: textures, small art, and the
furniture more than one of them needs. The rooms themselves are in
gen_case_rooms.py.
"""
import math, random
from pathlib import Path
import numpy as np
from PIL import Image
import gen_study_kit as K
from gen_study_kit import Group, paint, noise, ramp, tex, region, PPU, REG, TEX

K.OUT = Path(__file__).resolve().parent.parent / "Assets/_Project/Art/Rooms/Cases"
R = random.Random(31)
SAND = ramp("6d6152", "8b7d68", "a89a80", "c4b797", "dccfae", "efe5c8")
PALE = ramp("67727c", "8a96a0", "aab5bb", "c6cfd0", "dde3df", "f2f4ec")
VERD = ramp("2b4a47", "3e6a62", "5b8d80", "86b3a1", "b7d6c4", "e2f1e4")
LEAF = ramp("16321f", "24502c", "387238", "559447", "82b75c", "b6d983")
SOIL = ramp("20140f", "33211a", "4a3126", "654536", "80604c")
TERRA = ramp("4c2218", "733425", "9c4a33", "c06a48", "dc9068")
STEEL = ramp("20242e", "343b49", "505a6b", "76828f", "a4b0b8", "d4dde0")
COPPER = ramp("48200f", "7a3a1c", "ad5c2c", "d88a4a", "f3bd80")
MIDN = ramp("0f1428", "18203c", "243055", "344573", "4c6094", "7389bb")
SNOW = ramp("5a6f9c", "7f97c2", "a5bbdd", "c6d8ee", "e2eefa", "ffffff")
DAWN = ramp("8fb0cf", "a9c8dd", "c6dbe4", "e4e8e0", "f7ecd2", "fff6df")

# ---------------------------------------------------------------- surfaces
def blocks(name, pal, rows=4, cols=3, lo=.34, hi=.66, seed=1, strength=1.2):
    """Dressed stone: big courses, thin joints."""
    H, W = 64, 96; v = np.zeros((H, W)); h = np.zeros((H, W)); q = random.Random(seed); bh, bw = H//rows, W//cols
    for r in range(rows):
        for c in range(cols+1):
            x0 = c*bw-(bw//2 if r % 2 else 0); t = q.uniform(lo, hi); a, b = max(0, x0+1), min(W, x0+bw)
            if b <= a: continue
            v[r*bh+1:r*bh+bh, a:b] = t; h[r*bh+1:r*bh+bh, a:b] = .8; v[r*bh+1, a:b] += .14; v[r*bh+bh-1, a:b] -= .12
    tex(name, paint(np.clip(v+(noise(H, W, 4, 4, 300+seed)-.5)*.20+(noise(H, W, 2, 2, 301+seed)-.5)*.10, 0, 1), pal, .4), h, strength=strength)

def flags(name, pal, seed=2, moss=None):
    v = np.zeros((128, 128)); h = np.zeros((128, 128)); q = random.Random(seed)
    for r in range(5):
        y0 = [0, 24, 50, 74, 102, 128][r]; y1 = [0, 24, 50, 74, 102, 128][r+1]; x = -q.randrange(4, 26)
        while x < 128:
            w = q.choice([22, 28, 34, 40]); t = q.uniform(.34, .68); a, b = max(0, x+1), min(128, x+w)
            if b > a: v[y0+1:y1, a:b] = t; h[y0+1:y1, a:b] = .8; v[y0+1, a:b] += .12; v[y1-1, a:b] -= .08
            x += w
    n = noise(128, 128, 4, 4, 310+seed); a = paint(np.clip(v+(n-.5)*.20+(noise(128, 128, 16, 16, 311+seed)-.5)*.16, 0, 1), pal, .45)
    if moss is not None:
        m = (h < .1) & (noise(128, 128, 8, 8, 312+seed) > .52); a[m] = moss[2]; m = (h > .1) & (noise(128, 128, 8, 8, 313+seed)*.7+n*.3 > .76); a[m] = (a[m]*.55+np.array(moss[2])*.45).astype(np.uint8)
    tex(name, a, h, strength=1.2)

def parquet(name, pal, seed=5):
    """Herringbone."""
    N = 64; v = np.zeros((N, N)); h = np.full((N, N), .8); q = np.random.default_rng(seed); tone = q.uniform(.30, .72, (16, 16))
    for y in range(N):
        for x in range(N):
            bx, by = x//8, y//8; k = (bx-by) % 4
            if k < 2: u, w, i = (x-(by % 4)*8) % 16, y % 8, (by, ((x-(by % 4)*8)//16) % 8)
            else: u, w, i = (y-((bx+2) % 4)*8) % 16, x % 8, (8+bx, ((y-((bx+2) % 4)*8)//16) % 8)
            v[y, x] = tone[i[0] % 16, i[1] % 16]+.06*math.sin(u*1.3+w)
            if w == 0 or u == 0: v[y, x] = .06; h[y, x] = .2
            elif w == 1: v[y, x] += .10
    tex(name, paint(np.clip(v, 0, 1), pal, .4), h, strength=.8)

def plaster(name, pal, seed, base=.55):
    v = base+(noise(64, 64, 16, 16, seed)-.5)*.30+(noise(64, 64, 4, 4, seed+1)-.5)*.14; tex(name, paint(v, pal, .5), v*.3)

def crate(name="crate", pal=None):
    v = np.zeros((32, 32)); h = np.full((32, 32), .5)
    for k in range(4): v[k*8:k*8+8] = .42+.10*(k % 2); v[k*8] = .06; h[k*8] = .1; v[k*8+1] += .14
    v += (noise(32, 32, 2, 16, 340)-.5)*.22
    for (y0, y1, x0, x1) in ((0, 32, 0, 5), (0, 32, 27, 32), (0, 5, 0, 32), (27, 32, 0, 32)): v[y0:y1, x0:x1] = .64+(noise(32, 32, 4, 4, 341)-.5)[y0:y1, x0:x1]*.2; h[y0:y1, x0:x1] = .9
    v[5, 5:27] = v[5:27, 5] = .04; v[0] = v[:, 0] = .86; v[-1] = v[:, -1] = .10
    for y, x in ((2, 2), (2, 29), (29, 2), (29, 29)): v[y, x] = 0
    tex(name, paint(np.clip(v, 0, 1), K.OAK if pal is None else pal, .3), h, strength=1.2)

def windows():
    """Two things to look out on: the study's snowy night, and a snowy morning."""
    K.view()
    H, W = 112, 352; yy, xx = np.mgrid[0:H, 0:W]; v = .10+.80*(yy/H)**1.1; d = np.hypot((xx-250)*.8, yy-58); v += np.clip(1-d/110, 0, 1)*.35
    a = paint(np.clip(v, 0, 1), DAWN, .8); a[d < 9] = (255, 252, 236)
    far = 70+6*np.sin(xx/29.0)+3*np.sin(xx/11.0); a[yy > far] = SNOW[2]; near = 86+5*np.sin(xx/41.0+1); a[yy > near] = SNOW[4]; a[yy > near+5] = SNOW[5]
    q = random.Random(8)
    for _ in range(30):
        tx, s = q.randrange(0, W), q.randrange(14, 34); ty = int(86+5*math.sin(tx/41.0+1))+q.randrange(0, 5)
        for r in range(s):
            w = int((r % 6+1)*.55+r*.21); y = ty-s+r
            if 0 <= y < H: a[y, max(0, tx-w):min(W, tx+w+1)] = (LEAF[1]*.7+DAWN[1]*.3).astype(np.uint8) if r % 6 > 1 else SNOW[5]
    a[104:] = SNOW[4]; tex("morning", a, emit=1.05)

def cutouts():
    f = np.zeros((32, 32, 3), np.uint8); al = np.zeros((32, 32), bool); f[:] = VERD[3]                      # glazing bars
    al[:, :3] = al[:3] = True; al[:, 15:17] = True; f[:, 0] = f[0] = VERD[5]; f[:, 2] = f[2] = VERD[1]; f[3:, 15] = VERD[4]; tex("glazing", f, cutout=al)
    f = np.zeros((32, 32, 3), np.uint8); al = np.zeros((32, 32), bool); f[:] = K.MOON[5]                     # a pane with a shine on it
    al[0] = al[-1] = al[:, 0] = al[:, -1] = True
    for k in range(9): al[20-k, 6+k] = al[25-k, 9+k] = k % 3 != 2
    tex("pane", f, cutout=al, emit=.25)
    H, W = 112, 192; f = np.zeros((H, W, 3), np.uint8); al = np.zeros((H, W), bool); f[:] = K.CREAM[2]; n = noise(H, W, 2, 2, 351)    # the drill square
    def box(x0, y0, x1, y1, t=3): al[y0:y0+t, x0:x1] = al[y1-t:y1, x0:x1] = al[y0:y1, x0:x0+t] = al[y0:y1, x1-t:x1] = True
    box(0, 0, W, H); box(6, 6, W-6, H-6, 1); al[8:26, 95:97] = al[84:H-8, 95:97] = True
    for k in range(4):
        x0 = 27+k*36; box(x0, 38, x0+30, 72, 2)
        for j in range(k+1): xx_ = x0+15-(k*5)//2+j*5; al[48:62, xx_:xx_+2] = True
    f[38:72] = K.GOLD[3]; tex("court", f, cutout=al & (n > .22))

def chalkboard():
    """What Aha was in the middle of: a jigsaw piece, a curve, and a question."""
    H, W = 68, 148; v = .34+(noise(H, W, 8, 16, 361)-.5)*.30+(noise(H, W, 4, 4, 362)-.5)*.10; a = paint(v, ramp("142a26", "1c3a33", "264a40", "325c4f"), .5); C = K.CREAM[4]; Y = K.GOLD[4]
    def dot(x, y, c=C):
        if 0 <= int(y) < H and 0 <= int(x) < W: a[int(y), int(x)] = c
    def line(p, c=C):
        for (x0, y0), (x1, y1) in zip(p, p[1:]):
            for t in np.linspace(0, 1, int(max(abs(x1-x0), abs(y1-y0)))*2+2): dot(x0+(x1-x0)*t, y0+(y1-y0)*t, c)
    def ring(cx, cy, r, a0=0, a1=360, c=C):
        for d in range(a0, a1, 4): dot(cx+r*math.cos(math.radians(d)), cy+r*math.sin(math.radians(d)), c)
    x, y = 10, 16                                                    # the piece
    line([(x, y), (x+9, y)]); ring(x+13, y-3, 4, 130, 410); line([(x+17, y), (x+26, y), (x+26, y+9)]); ring(x+29, y+13, 4, -140, 140); line([(x+26, y+17), (x+26, y+26), (x, y+26), (x, y+17)]); ring(x+3, y+13, 4, -140, 140); line([(x, y+9), (x, y)])
    line([(54, 48), (54, 12)]); line([(54, 48), (96, 48)]); line([(54+t, 46-30*(t/40)**2.2) for t in range(0, 41, 2)], Y)          # the curve
    for t in (0, 14, 28, 40): dot(54+t, 49); dot(54+t, 50)
    for k, r in enumerate((58, 62)): line([(55, r), (94-k*14, r)], K.CREAM[2])
    ring(118, 20, 9, 180, 400, Y); line([(125, 26), (118, 33), (118, 39)], Y); ring(118, 45, 1, 0, 360, Y)                          # the question
    for k in range(5): line([(134, 10+k*5), (134+8-(k*3) % 5, 10+k*5)], K.CREAM[2])
    line([(8, 54), (40, 54)]); line([(8, 59), (30, 59)], K.CREAM[2]); line([(104, 56), (140, 56)]); line([(104, 61), (128, 61)], K.CREAM[2])
    m = noise(H, W, 8, 24, 363) > .78; a[m] = (a[m]*.7+np.array(K.CREAM[1])*.3).astype(np.uint8)     # half rubbed out
    tex("chalkboard", a)

def surfaces():
    K.floorboards("boards_stage", ramp("1d1512", "2c1f19", "3d2b22", "4e382c", "60473a", "73584a", "8a6c5b"))
    flags("flags_hall", K.STONE, 2); flags("flags_shop", ramp("2e2827", "443b37", "5a4e47", "716258", "8a796c", "a39282"), 6); flags("flags_pale", SAND, 4, LEAF)
    blocks("blocks", K.STONE, seed=1); blocks("blocks_pale", SAND, 4, 4, .40, .74, 3)
    K.brickwork("brick"); K.brickwork("brick_dark", ramp("1c1518", "2a1f22", "39292b", "493536", "5a4342", "6e5450")); K.brickwork("brick_shop", ramp("2a1f1c", "443029", "5e4337", "785747", "926e59", "b08a70", "cba98b")); parquet("parquet", K.OAK)
    K.wood("walnut", K.WALNUT, 21, .34, .74); K.wood("oak", K.OAK, 23, .40, .80); K.wood("wood_dark", K.WALNUT, 25, .10, .34); K.wood("white", PALE, 27, .50, .92); K.wood("verd", VERD, 29, .30, .72)
    K.panelling("panelling"); K.panelling("panel_navy", MIDN); K.panelling("panel_green", ramp("10261f", "17382c", "20503d", "2f6c50", "4b8c68", "7fb58c", "a9d2ad"))
    plaster("plaster_cream", SAND, 371, .52); plaster("plaster_blue", ramp("2b3752", "3a4a6b", "4c6085", "6379a0", "8098ba"), 373, .46); plaster("soil", SOIL, 375, .42); plaster("canvas", SAND, 377, .60)
    crate(); K.drapes(); K.drapes("drapes_navy", K.NAVY); K.stonework()
    for n, p, s in (("wine", K.WINE, 31), ("green", K.GREEN, 32), ("navy", K.NAVY, 33), ("gold", K.GOLD, 34), ("cream", K.CREAM, 35), ("terra", TERRA, 37), ("steel", STEEL, 38), ("copper", COPPER, 39), ("snow", SNOW, 40), ("sack", SAND, 41)): K.cloth(n, p, s)
    v = .5+(noise(32, 32, 4, 4, 206)-.5)*.6; tex("leaves", paint(v, LEAF, .8), v, strength=1.4)
    K.solids(); K.flames(); windows(); cutouts(); chalkboard()
    tex("coals", paint(np.clip(.30+(noise(16, 16, 2, 2, 381)-.4)*1.3, 0, 1), K.FIRE, .6), emit=1.7); tex("bulb", np.full((8, 8, 3), (255, 226, 168), np.uint8), emit=2.2)
    m = np.linspace(.9, .4, 48)[:, None]*np.ones((1, 32)); yy, xx = np.mgrid[0:48, 0:32]; m[(xx+yy) % 40 < 5] += .2; tex("mirror", paint(np.clip(m, 0, 1), ramp("3d4a68", "5b6b8c", "8193ae", "aebccb", "dbe4e8"), .5), emit=.22)
    tex("water", paint(.5+(noise(32, 32, 4, 8, 383)-.5)*.6, K.MOON, .6), emit=.15); tex("paperwhite", paint(.82+(noise(16, 16, 4, 4, 384)-.5)*.2, K.CREAM, .3))

# ---------------------------------------------------------------- small art
def leafy(w, h):
    return np.zeros((h, w, 3), np.uint8), np.zeros((h, w), bool)

def frond(a, m, x, y, ang, ln, droop, pal, width=1.6):
    for s in np.linspace(0, 1, 60):
        px, py = x+math.cos(ang)*ln*s, y-math.sin(ang)*ln*s+droop*s*s
        for o in np.arange(-width*(1.1-s)-1, width*(1.1-s)+1.1, .8):
            xx, yy = int(round(px+o*math.sin(ang)*.5)), int(round(py+o))
            if 0 <= yy < m.shape[0] and 0 <= xx < m.shape[1]: a[yy, xx] = pal[min(len(pal)-1, max(1, 2+int(2.6*s)+(1 if o < 0 else -1)))]; m[yy, xx] = True

def pot(a, m, cx, y0, w, h, pal=TERRA):
    for r in range(h):
        ww = w/2-(r/h)*w*.16 if r > 2 else w/2+1
        for x in range(int(cx-ww), int(cx+ww)): a[y0+r, x] = pal[min(4, max(0, 4-int((x-cx+ww)/(2*ww)*4)-(1 if r == 3 else 0)))]; m[y0+r, x] = True

def greenery():
    q = random.Random(17)
    a, m = leafy(46, 62); pot(a, m, 23, 46, 18, 15)                                                          # a palm
    for r in range(22): x = 23+int(1.5*math.sin(r/6)); a[25+r, x-1:x+2] = K.WALNUT[3+(r % 3 == 0)*2]; m[25+r, x-1:x+2] = True
    for k in range(11): frond(a, m, 23, 25, math.pi*(.02+.96*k/10), 19+3*math.sin(k*3), 13*abs(math.cos(math.pi*k/10))+3, LEAF)
    region("palm", a, m)
    a, m = leafy(46, 60); pot(a, m, 23, 45, 20, 14); a[30:46, 22:25] = K.WALNUT[4]; m[30:46, 22:25] = True      # an orange tree
    yy, xx = np.mgrid[0:60, 0:46]; n = noise(60, 46, 3, 3, 391)[:60, :46]; r = np.hypot((xx-23)/19, (yy-18)/16); c = r+(n-.5)*.34 < .92
    a[c] = paint(np.clip(.72-(xx+yy-30)/70+(n-.5)*.7, .12, 1), LEAF, .8)[c]; m |= c
    for (x, y) in ((13, 14), (22, 8), (32, 13), (17, 24), (27, 20), (35, 23), (10, 22), (25, 29)): a[y:y+4, x:x+4] = (238, 142, 44); a[y, x:x+2] = (255, 198, 104); a[y+3, x+1:x+4] = (186, 92, 30)
    region("orange", a, m)
    for i, (c0, c1) in enumerate((((214, 70, 84), (250, 150, 140)), ((238, 184, 72), (255, 232, 150)), ((126, 98, 196), (190, 168, 238)), ((236, 236, 240), (255, 255, 255)))):
        a, m = leafy(30, 26)
        for k in range(12): frond(a, m, 15, 25, math.pi*(.10+.80*k/11), 13+q.randrange(4), 4, LEAF, 1.1)
        for k in range(9):
            x, y = 3+q.randrange(23), 2+q.randrange(11)
            for t in np.linspace(0, 1, 20): X, Y_ = int(x+1+(14-x)*t*.6), int(y+2+(23-y)*t); a[Y_, X] = LEAF[2]; m[Y_, X] = True
            for (dx, dy) in ((0, 1), (1, 0), (2, 1), (1, 2), (1, 1)): a[y+dy, x+dx] = c1 if dy == 0 else c0; m[y+dy, x+dx] = True
            a[y+1, x+1] = K.GOLD[3]
        region(f"flowers{i}", a, m)
    a, m = leafy(34, 46)                                                                                      # a hanging basket
    for r in range(16): a[r, 17-r//2-1:17-r//2+1] = a[r, 17+r//2:17+r//2+2] = K.IRON[3]; m[r, 17-r//2-1:17-r//2+1] = m[r, 17+r//2:17+r//2+2] = True
    for r in range(9): a[16+r, 7+r//2:27-r//2] = K.WALNUT[4 if r % 3 else 2]; m[16+r, 7+r//2:27-r//2] = True
    for k in range(15): frond(a, m, 17, 16, math.pi*(-.06+1.12*k/14), 13+q.randrange(5), 14+q.randrange(8), LEAF, 1.2)
    for k in range(8): x, y = 5+q.randrange(24), 13+q.randrange(16); a[y:y+2, x:x+2] = (228, 96, 128); m[y:y+2, x:x+2] = True
    region("basket", a, m)
    a, m = leafy(34, 60)                                                                                      # ivy, hanging down a post
    for k in range(5):
        x = 4+k*7
        for y in range(0, q.randrange(26, 58)):
            xx_ = int(x+2*math.sin(y/5+k)); a[y, min(33, xx_)] = LEAF[1]; m[y, min(33, xx_)] = True
            if y % 4 == k % 4:
                s = 1 if (y//4) % 2 else -1
                for (dx, dy) in ((1, 0), (2, 0), (2, 1), (1, 1), (3, 0), (1, -1), (2, -1)):
                    X, Y_ = xx_+s*dx, y+dy
                    if 0 <= X < 34 and 0 <= Y_ < 60: a[Y_, X] = LEAF[3 if dy < 1 else 2]; m[Y_, X] = True
    region("ivy", a, m)
    a, m = leafy(18, 22); yy, xx = np.mgrid[0:22, 0:18]                                                       # a seedling under a bell jar
    for k in range(5): frond(a, m, 9, 20, math.pi*(.2+.6*k/4), 8, 2, LEAF, 1)
    r = np.hypot((xx-8.5)/7.6, (yy-9)/8.0); e = ((np.abs(r-1) < .12) & (yy <= 9)) | ((np.abs(np.abs(xx-8.5)-7.5) < .6) & (yy > 9) & (yy < 21)); a[e] = PALE[4]; m |= e; a[20:22, 1:17] = K.OAK[4]; m[20:22, 1:17] = True; a[0:2, 8:10] = PALE[5]; m[0:2, 8:10] = True; a[5:9, 4] = (255, 255, 255); m[5:9, 4] = True
    region("belljar", a, m)
    a, m = leafy(22, 14)                                                                                       # moss and small weeds
    for k in range(9): frond(a, m, 11, 13, math.pi*(.08+.84*k/8), 7+q.randrange(4), 3, LEAF, .8)
    region("tuft", a, m)

def fittings():
    """Things with writing or faces on them."""
    q = random.Random(23)
    def board(name, w, h, draw):
        a = np.zeros((h, w, 3), np.uint8); a[:] = K.OAK[4]; a[noise(h+8, w+8, 1, 1, 77)[:h, :w] > .6] = K.OAK[3]; a[:2] = a[-2:] = K.WALNUT[3]; a[:, :2] = a[:, -2:] = K.WALNUT[3]; a[0] = a[:, 0] = K.WALNUT[5]; draw(a); region(name, a)
    def sheets(a, items):
        for (x, y, w, h, c) in items:
            a[y:y+h, x:x+w] = c; a[y+h-1, x:x+w] = (np.array(c)*.72).astype(np.uint8); a[y+2:y+h-2:2, x+1:x+w-2] = (np.array(c)*.55).astype(np.uint8); a[y, x+w//2] = K.WINE[4]
    board("orders", 34, 34, lambda a: sheets(a, [(4, 4, 11, 12, K.CREAM[4]), (18, 4, 11, 12, K.CREAM[4]), (4, 18, 11, 12, K.CREAM[4]), (18, 18, 11, 12, K.CREAM[4])]))
    a = np.zeros((44, 38, 3), np.uint8); m = np.zeros((44, 38), bool)                                          # the Captain's crest
    for y in range(44):
        w = 18 if y < 24 else int(18*math.sqrt(max(0, 1-((y-24)/19.5)**2)))
        for x in range(19-w, 19+w): a[y, x] = (K.NAVY[3] if (x < 19) == (y < 21) else K.GOLD[2]); m[y, x] = True; 
        if w: a[y, 19-w:19-w+2] = K.GOLD[4]; a[y, 19+w-2:19+w] = K.GOLD[1]
    a[:2, 1:37] = K.GOLD[4]
    for k in range(30):
        for (x, c) in ((4+k, K.CREAM[4]), (33-k, K.CREAM[4])): a[6+k if 6+k < 40 else 39, x:x+2] = c if k % 4 else K.IRON[0]
    a[18:24, 16:22] = K.WINE[3]; a[19:23, 17:21] = K.WINE[4]; region("crest", a, m)
    a = np.zeros((56, 22, 3), np.uint8); m = np.zeros((56, 22), bool)                                          # banner
    for y in range(56): d = 0 if y < 46 else (y-46); m[y, :] = True; m[y, 11-d if d else 11:11+d if d else 11] = False if d else m[y, 11:11]
    f = .5+.3*np.sin(np.arange(22)/22*math.pi*4); a[:] = paint(np.tile(f, (56, 1)), K.NAVY, .4); a[:3] = K.GOLD[2]; a[:, 0:2] = a[:, -2:] = K.GOLD[2]; a[40:43] = K.GOLD[2]
    a[12:30, 9:13] = K.GOLD[3]; a[12:15, 6:16] = K.GOLD[3]; a[27:30, 6:16] = K.GOLD[2]; region("banner", a, m)
    a = np.zeros((40, 14, 3), np.uint8); a[:] = K.WALNUT[4]; a[noise(40, 16, 20, 2, 12)[:, :14] > .55] = K.WALNUT[3]; yy, xx = np.mgrid[0:40, 0:14]; d = np.hypot(xx-6.5, yy-8.5)     # pendulum clock
    a[d < 6] = K.GOLD[2]; a[d < 5] = K.CREAM[4]; a[5:9, 6] = a[8, 6:10] = K.IRON[0]; a[17:37, 3:11] = K.IRON[1]; a[18:36, 4:10] = K.NAVY[1]; a[18:31, 6:8] = K.GOLD[2]; a[30:34, 5:9] = K.GOLD[4]; a[0] = a[:, 0] = K.WALNUT[6]; a[:, -1] = a[-1] = K.WALNUT[0]; region("clock", a)
    for i, (n, ca, h1, h2) in enumerate(((20, K.GOLD, 40, 200), (16, COPPER, 100, 330), (24, STEEL, 300, 60))):   # round clocks
        yy, xx = np.mgrid[0:n, 0:n]; c = (n-1)/2; d = np.hypot(xx-c, yy-c); a = np.zeros((n, n, 3), np.uint8); a[d < c+.6] = ca[2]; a[(d < c+.6) & (xx+yy < n-2)] = ca[4]; a[d < c-1.6] = K.CREAM[4]
        for k in range(12): a[int(round(c+(c-3)*math.sin(k*math.pi/6))), int(round(c+(c-3)*math.cos(k*math.pi/6)))] = K.IRON[1]
        for ang, L in ((h1, c*.42), (h2, c*.66)):
            for t in np.linspace(0, L, 14): a[int(round(c-t*math.cos(math.radians(ang)))), int(round(c+t*math.sin(math.radians(ang))))] = K.IRON[0]
        region(f"dialclock{i}", a, d < c+.6)
    for i in range(2):                                                                                         # gauges
        a = np.zeros((14, 14, 3), np.uint8); yy, xx = np.mgrid[0:14, 0:14]; d = np.hypot(xx-6.5, yy-6.5); a[d < 7] = K.GOLD[2]; a[d < 5.4] = K.CREAM[4]
        for t in range(5): a[int(round(7-t*(.9 if i else .4))), int(round(6.5+t*(.4 if i else -.9)))] = K.WINE[3]
        region(f"gauge{i}", a, d < 7)
    a = np.zeros((36, 64, 3), np.uint8); a[:] = K.OAK[3]; a[2::4, 2::4] = K.WALNUT[1]; a[:2] = a[-2:] = K.WALNUT[2]; a[:, :2] = a[:, -2:] = K.WALNUT[2]                      # pegboard
    def tool(x, y, L, head):
        a[y+4:y+L, x+1:x+3] = (K.WINE[4] if x % 2 else K.GOLD[3]); a[y+4:y+L, x+3] = K.WALNUT[0]; a[y:y+4, x-1:x+5] = STEEL[5 if head else 4]; a[y+3, x-1:x+5] = STEEL[2]
    for k, (x, L, h_) in enumerate(((6, 22, 1), (14, 26, 0), (23, 18, 1), (31, 24, 0), (39, 20, 1), (48, 27, 0), (56, 21, 1))): tool(x, 5, L, h_)
    region("pegboard", a)
    for i, (sky, fg) in enumerate(((K.MOON, K.GREEN), (K.FIRE, K.NAVY))):                                       # theatre bills
        a = np.zeros((34, 22, 3), np.uint8); a[:] = K.CREAM[3]; a[0] = a[:, 0] = K.CREAM[5]; a[-1] = a[:, -1] = K.CREAM[1]; a[3:6, 3:19] = K.WINE[3]; a[8:22, 3:19] = sky[3]; a[17:22, 3:19] = fg[2]; a[10:18, 9:13] = K.IRON[1]; a[12:14, 7:15] = K.IRON[1]; a[25:31:2, 4:18] = K.WALNUT[3]; region(f"bill{i}", a)
    a = np.zeros((22, 40, 3), np.uint8); m = np.zeros((22, 40), bool); yy, xx = np.mgrid[0:22, 0:40]            # a red herring, painted on board
    e = ((xx-17)/15.5)**2+((yy-11)/8.0)**2 < 1; t = (xx >= 29) & (np.abs(yy-11) < (xx-28)*.95+1) & (xx < 39); m = e | t; a[m] = K.WINE[4]; a[e & (yy < 8)] = K.WINE[5]; a[e & (yy > 14)] = K.WINE[2]
    a[e & ((xx+yy*2) % 6 == 0) & (xx > 10)] = K.WINE[3]; a[8:11, 6:9] = K.CREAM[5]; a[9, 7] = K.IRON[0]; a[5:17, 11] = K.WINE[2]; a[t & (yy % 3 == 0)] = K.WINE[2]; region("herring", a, m)
    a = np.zeros((40, 34, 3), np.uint8); yy, xx = np.mgrid[0:40, 0:34]; d1 = np.hypot(xx-14, yy-19); d2 = np.hypot(xx-22, yy-15); m = (d1 < 14) & (d2 > 13); a[:] = K.GOLD[3]; a[(d1 < 14) & (xx < 6)] = K.GOLD[4]; a[(d1 > 11)] = K.GOLD[2]; region("moon", a, m)
    a, m = leafy(40, 22)                                                                                        # painted cloud
    for (cx, cy, r) in ((10, 14, 8), (20, 10, 10), (30, 14, 8)): yy, xx = np.mgrid[0:22, 0:40]; e = np.hypot(xx-cx, yy-cy) < r; a[e] = SNOW[4]; a[e & (yy > 15)] = SNOW[2]; m |= e
    a[:, :][m & (np.roll(~m, 1, 0))] = SNOW[5]; region("cloud", a, m)
    for i, (c, trim) in enumerate(((K.WINE, K.GOLD), (K.NAVY, K.CREAM), (K.GREEN, K.GOLD), (K.GOLD, K.WINE), (ramp("38163a", "5a2556", "813a77", "a7579a", "cf86c0"), K.CREAM), (K.CREAM, K.NAVY), (K.IRON, K.WINE))):
        a, m = leafy(17, 38)                                                                                    # costumes on hangers
        for y in range(38):
            w = 1 if y < 3 else 6 if y < 9 else 5 if y < 17 else min(8, 5+(y-17)//5)
            v = .75-np.abs(np.linspace(-1, 1, 2*w+1)+.3)*.5; a[y, 8-w:8+w+1] = paint(v[None], c, .3)[0]; m[y, 8-w:8+w+1] = True
        a[0:3, 8] = K.IRON[3]; a[16:18, 4:13] = trim[3]; a[35:37][m[35:37]] = trim[2]; a[4:16, 8] = trim[2]; region(f"costume{i}", a, m)
    def sil(name, w, h, rowsdef, pal):
        a, m = leafy(w, h)
        for y, (x0, x1) in enumerate(rowsdef):
            if x1 >= x0: a[y, x0:x1+1] = paint(np.linspace(.8, .25, x1-x0+1)[None], pal, .3)[0]; m[y, x0:x1+1] = True
        region(name, a, m)
    sil("bust", 18, 26, [(6, 11), (5, 12), (4, 13), (4, 13), (4, 13), (4, 14), (4, 13), (5, 13), (5, 12), (6, 12), (7, 11), (7, 11), (6, 12), (3, 14), (2, 15), (2, 15), (2, 15), (3, 14), (5, 12), (6, 11), (6, 11), (5, 12), (4, 13), (3, 14), (3, 14), (3, 14)], PALE)
    a = np.zeros((26, 26, 3), np.uint8); yy, xx = np.mgrid[0:26, 0:26]; d = np.hypot(xx-12.5, yy-12.5)           # archery roundel
    for r, c in ((13, K.CREAM[4]), (10.5, K.NAVY[3]), (7.6, K.WINE[4]), (4.4, K.GOLD[3])): a[d < r] = c
    region("roundel", a, d < 13)
    for k in range(3): region(f"globe{k}", *(lambda a, m: (a, m))(*ball(12+4*k, (K.MOON, TERRA, K.GOLD)[k])))
    a = np.zeros((26, 18, 3), np.uint8); a[:] = K.GREEN[2]; a[0] = a[:, 0] = K.GREEN[4]; a[-1] = a[:, -1] = K.GREEN[0]; a[4:14, 3:15] = VERD[4]; a[4:14, 8:10] = K.GREEN[1]; a[8:10, 3:15] = K.GREEN[1]; a[17:23, 3:15] = K.GREEN[1]; a[18:22, 4:14] = K.GREEN[3]; a[15, 14] = K.GOLD[4]; region("sheddoor", a)

def ball(n, pal):
    yy, xx = np.mgrid[0:n, 0:n]; c = (n-1)/2; d = np.hypot(xx-c, yy-c); l = np.clip(.9-np.hypot(xx-c*.6, yy-c*.6)/n*1.1, 0, 1)
    return paint(l, pal, .5), d < c+.55

def clue_art():
    """Everything there is to find in Cases 2 to 5, 32 to the unit, feet on the bottom row."""
    S = 32; I, C, G, W, O = K.IRON, K.CREAM, K.GOLD, K.WINE, K.OAK
    def new(): return np.zeros((S, S, 4), np.uint8)
    def px(a, x0, y0, x1, y1, c): a[max(0, y0):y1, max(0, x0):x1] = (*[int(v) for v in c], 255)
    def ink(a, c=(20, 16, 24)):
        m = a[..., 3] > 0; p = np.pad(m, 1); e = (p[:-2, 1:-1] | p[2:, 1:-1] | p[1:-1, :-2] | p[1:-1, 2:]) & ~m; a[e] = (*c, 255); return a
    def save(n, a): Image.fromarray(a).save(K.OUT/f"{n}.png")
    q = random.Random(41)
    def card(k):
        a = new(); px(a, 7, 5, 25, 31, C[4]); px(a, 7, 5, 25, 6, C[5]); px(a, 24, 5, 25, 31, C[2]); px(a, 7, 30, 25, 31, C[1]); px(a, 9, 7, 23, 8, K.NAVY[3]); px(a, 9, 28, 23, 29, K.NAVY[3]); px(a, 9, 7, 10, 29, K.NAVY[3]); px(a, 22, 7, 23, 29, K.NAVY[3])
        for j in range(k): x = 16-(k*4-1)//2+j*4-1; px(a, x, 10, x+2, 17, W[3])
        for r, w in ((19, 9), (21, 11), (23, 7)): px(a, 11, r, 11+w, r+1, K.WALNUT[3])
        px(a, 18, 24, 22, 28, W[3]); px(a, 18, 24, 20, 26, W[4]); return ink(a)
    a = new(); px(a, 0, 2, 32, 31, K.WALNUT[2]); px(a, 1, 3, 31, 30, K.WALNUT[4]); px(a, 3, 5, 29, 28, O[4])
    for _ in range(60): x, y = q.randrange(3, 29), q.randrange(5, 28); px(a, x, y, x+1, y+1, O[q.choice([3, 5])])
    b = card(1); m = b[..., 3] > 0; sh = np.zeros_like(m); sh[4:, 1:] = m[:-4, :-1]
    small = np.asarray(Image.fromarray(b).crop((6, 4, 26, 32))); mm = small[..., 3] > 0; t = a[3:31, 6:26]; t[mm] = small[mm]; px(a, 14, 3, 18, 6, W[4]); px(a, 14, 3, 16, 4, W[5]); save("clue_rule1", a)
    for k in (2, 3, 4): save(f"clue_rule{k}", card(k))
    # Case 3
    a = new()                                                           # one muddy boot, from above
    sole = {2: 3, 3: 4, 4: 5, 5: 6, 6: 6, 7: 6, 8: 6, 9: 6, 10: 6, 11: 6, 12: 5, 13: 5, 14: 4, 15: 4, 16: 4, 17: 3, 20: 4, 21: 5, 22: 5, 23: 5, 24: 5, 25: 4, 26: 3}
    for y, w in sole.items():
        cx = 16-(1 if y < 9 else 0); px(a, cx-w, y, cx+w, y+1, SOIL[1])
        for x in range(cx-w+1, cx+w-1):
            if (y+abs(x-cx)//2) % 4 == 0: a[y, x] = (0, 0, 0, 0)
            elif (y+abs(x-cx)//2) % 4 == 1: px(a, x, y, x+1, y+1, SOIL[2])
    for _ in range(30): x, y = q.randrange(4, 28), q.randrange(2, 31); px(a, x, y, x+1+q.randrange(2), y+1, SOIL[q.choice([1, 2])])
    save("clue_flat_bootprint", a)
    a = new()                                                           # soil spilled along the ledge, and the pot it came out of
    for x in range(2, 30): h = int(3+3.2*math.sin((x-2)/28*math.pi)+q.random()*1.6); px(a, x, 31-h, x+1, 32, SOIL[2]); px(a, x, 31-h, x+1, 32-h, SOIL[4 if q.random() < .5 else 3]); px(a, x, 30, x+1, 32, SOIL[1])
    px(a, 17, 18, 27, 29, TERRA[2]); px(a, 16, 16, 28, 19, TERRA[3]); px(a, 16, 16, 28, 17, TERRA[4]); px(a, 24, 19, 27, 29, TERRA[1]); px(a, 18, 16, 21, 18, SOIL[0]); px(a, 21, 16, 23, 22, SOIL[0]); px(a, 5, 24, 9, 28, TERRA[3]); px(a, 5, 24, 8, 25, TERRA[4])
    for (x, y) in ((11, 25), (13, 23), (12, 24), (14, 24)): px(a, x, y, x+1, y+3, LEAF[3])
    save("clue_soil", ink(a))
    a = new(); B = K.MOON                                               # one blue apron string: snagged at the top, torn at the end
    px(a, 3, 1, 17, 4, O[5]); px(a, 3, 1, 17, 2, O[6]); px(a, 13, 4, 16, 7, O[6]); px(a, 14, 7, 15, 9, O[6])
    P = [(12, 5), (11, 10), (12, 15), (11, 20), (9, 24), (11, 27), (16, 28), (22, 27), (26, 24)]
    for (x0, y0), (x1, y1) in zip(P, P[1:]):
        for t in np.linspace(0, 1, 30): x, y = int(round(x0+(x1-x0)*t)), int(round(y0+(y1-y0)*t)); px(a, x, y, x+5, y+3, B[3])
    for (x0, y0), (x1, y1) in zip(P, P[1:]):
        for t in np.linspace(0, 1, 30): x, y = int(round(x0+(x1-x0)*t)), int(round(y0+(y1-y0)*t)); px(a, x, y, x+1, y+1, B[5]); px(a, x+4, y+2, x+5, y+3, B[1])
    for k, (x, y) in enumerate(((30, 21), (31, 23), (29, 20), (31, 26))): px(a, x-1, y, x+1, y+1, B[4 if k % 2 else 5])      # threads
    save("clue_apron", ink(a))
    # Case 4
    a = new(); px(a, 1, 1, 31, 32, K.WALNUT[2]); px(a, 3, 3, 29, 32, K.WALNUT[4]); px(a, 15, 3, 17, 32, K.WALNUT[1]); px(a, 5, 5, 13, 30, K.WALNUT[3]); px(a, 19, 5, 27, 30, K.WALNUT[3]); px(a, 5, 5, 13, 6, K.WALNUT[1]); px(a, 19, 5, 27, 6, K.WALNUT[1])
    px(a, 9, 14, 24, 21, G[2]); px(a, 9, 14, 24, 15, G[4]); px(a, 9, 20, 24, 21, G[0]); px(a, 11, 16, 22, 19, G[1]); px(a, 17, 16, 26, 19, G[4]); px(a, 25, 12, 28, 23, G[3]); px(a, 25, 12, 28, 13, G[5]); px(a, 10, 17, 11, 18, I[0]); save("clue_latch", a)
    # A thread, not the glove it came off: the glove is what the player has to work out.
    a = new(); px(a, 5, 20, 27, 31, K.WALNUT[3]); px(a, 5, 20, 27, 21, K.WALNUT[5]); px(a, 5, 30, 27, 31, K.WALNUT[1]); px(a, 12, 22, 20, 29, G[2]); px(a, 12, 22, 20, 23, G[4]); px(a, 12, 28, 20, 29, G[0])
    px(a, 15, 13, 18, 24, G[3]); px(a, 15, 13, 16, 24, G[5]); px(a, 15, 11, 23, 14, G[3]); px(a, 15, 11, 23, 12, G[5]); px(a, 21, 13, 23, 17, G[2])
    path = [(22, 14), (25, 11), (28, 13), (27, 17), (23, 18), (21, 21), (24, 24), (28, 24), (29, 28)]; two = [(22, 14), (18, 16), (13, 15), (9, 17), (8, 21), (11, 24), (8, 27)]
    for P in (path, two):
        for (x0, y0), (x1, y1) in zip(P, P[1:]):
            for t in np.linspace(0, 1, 16): x, y = x0+(x1-x0)*t, y0+(y1-y0)*t; px(a, int(x), int(y), int(x)+1, int(y)+2, C[5]); px(a, int(x), int(y)+1, int(x)+1, int(y)+2, C[4])
    px(a, 20, 12, 24, 16, C[5])
    save("clue_silk", ink(a, (52, 42, 52)))
    a = new()                                                           # scuffs: two small shoes that shuffled
    for (cx, cy, d) in ((9, 8, 0), (17, 14, 1), (11, 21, 0), (21, 25, 1)):
        for y in range(7):
            w = [1, 2, 2, 2, 1, 2, 1][y]; px(a, cx-w, cy-3+y, cx+w, cy-2+y, (122, 104, 92) if y != 4 else (78, 62, 54))
        for t in range(6): px(a, cx+3+t, cy+(t//3)-d, cx+4+t, cy+1+(t//3)-d, (96, 80, 72))
    save("clue_flat_scuffs", a)
    a = new(); px(a, 3, 14, 27, 28, W[4]); px(a, 3, 14, 27, 15, W[5]); px(a, 3, 27, 27, 28, W[2]); px(a, 5, 16, 25, 26, C[3]); px(a, 5, 16, 25, 17, C[4]); px(a, 7, 18, 17, 20, W[3]); px(a, 7, 22, 19, 23, K.WALNUT[3]); px(a, 7, 24, 15, 25, K.WALNUT[3])     # a stub, torn down one side
    for y in range(14, 28): px(a, 25+[0, 1, 2, 1, 0, 2, 1][y % 7], y, 32, y+1, (0, 0, 0)); a[y, 25+[0, 1, 2, 1, 0, 2, 1][y % 7]:, 3] = 0
    px(a, 21, 18, 23, 24, G[2]); px(a, 2, 28, 28, 32, K.NAVY[2]); px(a, 2, 28, 28, 29, K.NAVY[4]); save("clue_stub", ink(a))
    # Case 5
    a = new(); px(a, 2, 20, 30, 31, O[3]); px(a, 2, 20, 30, 21, O[6]); px(a, 4, 22, 28, 27, K.WALNUT[1]); px(a, 4, 22, 28, 23, K.WALNUT[0]); px(a, 2, 28, 30, 31, O[4]); px(a, 2, 30, 30, 31, O[2]); px(a, 13, 28, 19, 30, G[2]); save("clue_tray", ink(a))
    a = new(); px(a, 4, 12, 28, 31, STEEL[2]); px(a, 4, 12, 28, 14, STEEL[4]); px(a, 25, 14, 28, 31, STEEL[1]); px(a, 5, 15, 9, 30, STEEL[3])      # the seam, welded all the way round
    for x in range(4, 28, 2): px(a, x, 19+(x//2) % 2, x+2, 21+(x//2) % 2, COPPER[3 if (x//2) % 2 else 2])
    for (x, y) in ((5, 14), (26, 14), (5, 29), (26, 29)): px(a, x, y, x+1, y+1, STEEL[5])
    save("clue_welded", ink(a))
    a = new(); px(a, 1, 17, 31, 31, K.WALNUT[2]); px(a, 2, 15, 15, 30, C[4]); px(a, 17, 15, 30, 30, C[4]); px(a, 15, 15, 17, 30, C[1]); px(a, 2, 15, 30, 16, C[5])      # the log, open
    for r in range(17, 29, 2): px(a, 4, r, 13, r+1, K.WALNUT[3]); px(a, 19, r, 28-(r % 3)*2, r+1, K.WALNUT[3])
    for x in (7, 10): px(a, x, 16, x+1, 29, W[4])
    px(a, 19, 21, 27, 22, W[3]); px(a, 26, 12, 28, 20, W[3]); save("clue_log", ink(a))
    a = new(); px(a, 9, 14, 23, 31, C[3]); px(a, 9, 14, 23, 15, C[5]); px(a, 21, 15, 23, 31, C[1])                             # a torn margin, pencilled sideways
    for x in (11, 13, 15, 17): px(a, x, 16+(x % 4), x+1, 29-(x % 3)*2, I[3])
    px(a, 23, 10, 25, 26, G[3]); px(a, 23, 10, 25, 12, W[4]); px(a, 23, 26, 25, 29, I[1]); save("clue_margin", ink(a))
    a = new(); px(a, 0, 6, 32, 27, K.WALNUT[1]); px(a, 1, 7, 31, 26, K.WALNUT[3]); px(a, 1, 7, 31, 8, K.WALNUT[5]); px(a, 2, 11, 30, 13, G[2]); px(a, 2, 11, 30, 12, G[4])     # five picks and a gap
    for k in range(6):
        x = 4+k*5
        if k == 3: px(a, x, 14, x+1, 24, K.WALNUT[2]); px(a, x-1, 14, x+2, 15, K.WALNUT[1]); continue
        px(a, x-1, 9, x+2, 16, W[3]); px(a, x-1, 9, x, 16, W[4]); px(a, x, 16, x+1, 25, STEEL[4]); px(a, x+1, 23, x+2, 25, STEEL[4])
    save("clue_rack", a)
    a = new()                                                           # brass curls, still bright
    for _ in range(26):
        cx, cy, r = q.uniform(5, 27), q.uniform(24, 29.5), q.uniform(1.2, 2.8); s0 = q.uniform(0, 6)
        for t in np.linspace(0, 4.4, 12): px(a, int(cx+r*math.cos(s0+t)), int(cy+r*.7*math.sin(s0+t)), int(cx+r*math.cos(s0+t))+1, int(cy+r*.7*math.sin(s0+t))+1, G[3 if t < 2 else 4 if t < 3 else 2])
    save("clue_shavings", ink(a, (70, 46, 24)))

def everything():
    K.OUT.mkdir(parents=True, exist_ok=True); K.new_atlas(512); surfaces(); K.atlas(); TEX.pop("atlas", None); greenery(); fittings(); tex("atlas", K.ATLAS, cutout=K.ATLAS_A); clue_art()

# ---------------------------------------------------------------- furniture
def shell(floor, upper, lower, rail="walnut", dado=1.2, crown="walnut", side_upper=None):
    g = Group("floor_kit"); T = TEX[floor]; w, d = 11*PPU/T["w"], 12*PPU/T["h"]
    g.quad(floor, [(-.5, 0, -4.5), (10.5, 0, -4.5), (10.5, 0, 7.5), (-.5, 0, 7.5)], (0, 1, 0), [(0, 0), (w, 0), (w, d), (0, d)], .25)
    def wall(name, L, turn, x, z, up):
        g = Group(name, x, z, turn)
        def band(t, y0, y1, zz):
            tw, th = TEX[t]["w"]/PPU, TEX[t]["h"]/PPU; g.quad(t, [(-L/2, y0, zz), (L/2, y0, zz), (L/2, y1, zz), (-L/2, y1, zz)], (0, 0, -1), [(0, 0), (L/tw, 0), (L/tw, (y1-y0)/th), (0, (y1-y0)/th)], .35)
        band(up, dado, K.WH, 0); band(lower, 0, dado, -.05); g.box(rail, 0, 0, -.06, L, .16, .10, cut=.5, occ=False); g.box(rail, 0, dado-.02, -.07, L, .08, .14, cut=.5, occ=False); g.box(crown, 0, K.WH-.16, -.09, L, .16, .18, cut=.5, occ=False); g.box(crown, 0, K.WH, -.12, L, .06, .26, occ=False)
    wall("wall_back", 11, 0, 5, 7.5, upper); wall("wall_left", 12, 3, -.5, 1.5, side_upper or upper); wall("wall_right", 12, 1, 10.5, 1.5, side_upper or upper)

def art(g, reg, x, y, z, scale=1.0, frame=None, d=.05):
    r = REG[reg]; w, h = r[2]/PPU*scale, r[3]/PPU*scale
    if frame: g.box(frame, x, y, z, w, h, d, front=reg)
    else:
        A = K.AS; g.quad("atlas", [(x-w/2, y, z), (x+w/2, y, z), (x+w/2, y+h, z), (x-w/2, y+h, z)], (0, 0, -1), [(r[0]/A, 1-(r[1]+r[3])/A), ((r[0]+r[2])/A, 1-(r[1]+r[3])/A), ((r[0]+r[2])/A, 1-r[1]/A), (r[0]/A, 1-r[1]/A)])
    return w, h

def table(name, x, z, w, d, h=.88, t="oak", leg=.09, cloth=None):
    g = Group(name, x, z); g.box(t, 0, h-.07, 0, w, .07, d, cut=.35)
    if cloth: g.box(cloth, 0, h-.34, 0, w+.04, .30, d+.04); g.box("gold", 0, h-.38, 0, w+.05, .05, d+.05, occ=False); g.box(cloth, 0, h-.03, 0, w+.04, .04, d+.04, occ=False)
    for sx in (-1, 1):
        for sz in (-1, 1): g.box(t, sx*(w/2-leg), 0, sz*(d/2-leg), leg, h-.07, leg, grain="y")
    g.solid(0, 0, w-.10, d-.10); return g

def bench(name, x, z, w=1.7, t="oak", back=False):
    g = Group(name, x, z); g.box(t, 0, .38, 0, w, .07, .36, cut=.4); g.box(t, 0, .20, .02, w-.3, .06, .06)
    for sx in (-1, 1): g.box(t, sx*(w/2-.16), 0, 0, .10, .38, .30, grain="y")
    if back: g.box(t, 0, .55, .15, w, .30, .05); [g.box(t, sx*(w/2-.2), .45, .15, .06, .14, .05, grain="y") for sx in (-1, 1)]
    g.solid(0, 0, w-.06, .34); return g

def stool(name, x, z, t="oak", seat="wine"):
    g = Group(name, x, z); g.box(t, 0, .46, 0, .42, .06, .42); g.box(seat, 0, .52, 0, .36, .05, .36)
    for sx in (-1, 1):
        for sz in (-1, 1): g.box(t, sx*.15, 0, sz*.15, .055, .46, .055, grain="y")
    g.box(t, 0, .20, 0, .30, .04, .04); g.solid(0, 0, .38, .38); return g

def crates(name, x, z, sizes):
    """sizes: (dx, y, dz, side), biggest first."""
    g = Group(name, x, z)
    for (dx, y, dz, s) in sizes: g.box("crate", dx, y, dz, s, s*.92, s)
    x0, x1 = min(a[0]-a[3]/2 for a in sizes if a[1] == 0), max(a[0]+a[3]/2 for a in sizes if a[1] == 0); z0, z1 = min(a[2]-a[3]/2 for a in sizes if a[1] == 0), max(a[2]+a[3]/2 for a in sizes if a[1] == 0)
    g.solid((x0+x1)/2, (z0+z1)/2, x1-x0-.04, z1-z0-.04); return g

def candle(g, x, y, z, h=.22, holder="brass"):
    g.box(holder, x, y, z, .13, .04, .13, occ=False); g.box("wax", x, y+.04, z, .07, h, .07, occ=False); g.box("glow", x, y+.05+h, z, .045, .09, .045, occ=False)

def lantern(g, x, z, drop, top=None):
    top = K.WH if top is None else top; y = top-drop
    g.box("iron", x, y+.32, z, .025, drop-.32, .025, occ=False); g.box("iron", x, y+.27, z, .22, .05, .22, occ=False); g.box("glow", x, y+.05, z, .13, .21, .13, occ=False); g.box("iron", x, y, z, .22, .05, .22, occ=False)
    for ox in (-.09, .09):
        for oz in (-.09, .09): g.box("iron", x+ox, y+.05, z+oz, .025, .21, .025, occ=False)

def posts(xs, z=7.40, t="walnut", corbel=True):
    g = Group("posts_kit")
    for x in xs:
        g.box(t, x, 0, z, .18, K.WH-.10, .16, grain="y", cut=.5, occ=False)
        if corbel: g.box(t, x, K.WH-.62, z-.18, .16, .34, .28, occ=False)

def window(g, x, y, W, H, strips, frame="walnut", z=7.44, cols=3, rows=4, sill=None, view="view"):
    """A hole in the back wall with weather in it."""
    strips.append(dict(tex=view, x=x, y=y+H/2, z=z, w=W, h=H, frames=16, fps=6)); zz = z-7.44
    for xx in (-W/2, W/2): g.box(frame, x+xx, y-.05, z-.08, .11, H+.1, .20, grain="y")
    g.box(frame, x, y+H, z-.08, W+.2, .12, .22); g.box(sill or frame, x, y-.10, z-.12, W+.3, .09, .34)
    for k in range(1, cols): g.box(frame, x-W/2+W*k/cols, y, z-.03, .045, H, .05, grain="y", occ=False)
    for k in range(1, rows): g.box(frame, x, y+H*k/rows, z-.03, W, .045, .05, occ=False)

def shaft(x0, x1, top, x2, x3, z, power, c=(.45, .65, 1.0), z0=7.3): return dict(r=c[0], g=c[1], b=c[2], power=power, p=[x2, .02, z, x3, .02, z, x1, top, z0, x0, top, z0])
def pool(p, power, across=3, down=4, c=(.40, .60, 1.0)): return dict(r=c[0], g=c[1], b=c[2], power=power, p=p, across=across, down=down)
def lamp(name, x, y, z, c, power, reach, shadows=False, mood="Steady"): return dict(name=f"Light_{name}", x=x, y=y, z=z, r=c[0], g=c[1], b=c[2], power=power, reach=reach, shadows=shadows, mood=mood)

def look(sky, equator, ground, fog, fog_from, fog_to, key, key_power, key_euler, lamps, key_shadow=.8, bg=(.055, .06, .09), exposure=.30, contrast=8, saturation=10, bloom=1.3, threshold=.85, vignette=.30,
         shadow_tint=(.46, .49, .58), light_tint=(.55, .50, .44), strips=(), shafts=(), pools=(), sparks=()):
    return dict(sky=sky, equator=equator, ground=ground, fog=fog, fogFrom=fog_from, fogTo=fog_to, key=key, keyPower=key_power, keyEuler=key_euler, keyShadow=key_shadow, bg=bg, exposure=exposure, contrast=contrast, saturation=saturation,
                bloom=bloom, threshold=threshold, vignette=vignette, shadowTint=shadow_tint, lightTint=light_tint, lamps=list(lamps), strips=list(strips), shafts=list(shafts), pools=list(pools), sparks=[dict(x=s[0], y=s[1], z=s[2]) for s in sparks])

def begin(): K.GROUPS.clear(); K.OCC.clear(); K.OWNER.clear(); K.HALOS.clear()
