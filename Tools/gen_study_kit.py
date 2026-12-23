#!/usr/bin/env python3
"""
Case 1's study as a kit of real geometry with hand-painted pixel textures.

The first study was tiles: sixteen-pixel pictures of furniture standing up on
a floor. This one is furniture. A bookcase is a box with shelves in it and a
hundred separate books on them, so a lamp can light the front of one and throw
the shadow of the next - which is what HD-2D actually is, and what a picture
of a bookcase can never do however well it is lit.

Everything is baked HERE, down to vertices, and written as JSON. The Unity
builder and the browser preview both just draw what they are given, so the two
cannot disagree about where a shelf is.

    python3 Tools/gen_study_kit.py

Units are world units, x right, y up, z into the screen (Unity's convention).
Textures are 32 pixels to the unit - twice the characters - and everything
snaps to that grid.
"""
import json, math, random
from pathlib import Path
import numpy as np
from PIL import Image

OUT = Path(__file__).resolve().parent.parent / "Assets/_Project/Art/Rooms/Study"
PPU = 32
rng = np.random.default_rng(7)
R = random.Random(7)

# ---------------------------------------------------------------- palettes
def ramp(*hexes):
    return np.array([[int(h[i:i+2], 16) for i in (0, 2, 4)] for h in hexes], np.uint8)

WALNUT = ramp("22130f", "331d16", "47291d", "5e3827", "784a31", "93603e", "b07a50")
OAK    = ramp("382119", "4c2d20", "633c29", "7c4e34", "966341", "b07b52", "c99567")
PAPER  = ramp("16272e", "1c323a", "234049", "2b4e57", "386069", "5d7f78")
GOLD   = ramp("4a2f18", "7a5122", "ab7a2f", "d6a845", "f2d277", "fff0b8")
STONE  = ramp("2b2730", "3d3742", "524a55", "6a606a", "857a80", "a39798")
BRICK  = ramp("3a1c1c", "552825", "71362e", "8c4738", "a45c46", "bb765b")
WINE   = ramp("2c0d18", "471423", "651d2e", "84293a", "a33c48", "c0585c")
NAVY   = ramp("12162a", "1a203c", "252e52", "34406b", "4a5a87")
GREEN  = ramp("10261f", "17382c", "20503d", "2f6c50", "4b8c68", "7fb58c")
CREAM  = ramp("6b5a48", "95815f", "bfa980", "dfcda4", "f3e8c8", "fffaea")
IRON   = ramp("111016", "1d1b24", "2c2a35", "413e4b", "5e5a68")
FIRE   = ramp("8a1f10", "cf3d14", "f47a1e", "ffb43a", "ffe27a", "fffbe0")
MOON   = ramp("101c3c", "1b3160", "2c4f8c", "4c7cb8", "86b4de", "cfe8f8")

BAYER = np.array([[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]]) / 16.0

def paint(value, pal, dither=0.55):
    """0..1 field to a palette, with ordered dither so steps look drawn."""
    h, w = value.shape
    b = np.tile(BAYER, (h//4+1, w//4+1))[:h, :w] - 0.5
    idx = np.clip(np.round(value*(len(pal)-1) + b*dither), 0, len(pal)-1).astype(int)
    return pal[idx]

def noise(h, w, cell_y, cell_x, seed):
    """Tiling value noise."""
    g = np.random.default_rng(seed).random((max(1, h//cell_y), max(1, w//cell_x)))
    ys = np.arange(h)/cell_y; xs = np.arange(w)/cell_x
    y0 = ys.astype(int) % g.shape[0]; x0 = xs.astype(int) % g.shape[1]
    y1 = (y0+1) % g.shape[0]; x1 = (x0+1) % g.shape[1]
    fy = (ys % 1)[:, None]; fx = (xs % 1)[None, :]
    fy = fy*fy*(3-2*fy); fx = fx*fx*(3-2*fx)
    return ((g[y0][:, x0]*(1-fx)+g[y0][:, x1]*fx)*(1-fy)
            + (g[y1][:, x0]*(1-fx)+g[y1][:, x1]*fx)*fy)

def normal_map(height, strength=1.6):
    """Height field to tangent-space normals. Rows run top-down in the image."""
    dx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * strength
    dy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * strength
    n = np.stack([-dx, dy, np.ones_like(height)], -1)
    n /= np.linalg.norm(n, axis=-1, keepdims=True)
    return ((n*0.5+0.5)*255).round().astype(np.uint8)

TEX = {}
def tex(name, rgb, height=None, emit=0.0, strength=1.6, cutout=None):
    img = rgb if cutout is None else np.dstack([rgb, cutout.astype(np.uint8)*255])
    Image.fromarray(img).save(OUT/f"{name}.png")
    if height is not None:
        Image.fromarray(normal_map(height, strength)).save(OUT/f"{name}_n.png")
    TEX[name] = dict(name=name, w=rgb.shape[1], h=rgb.shape[0],
                     normal=height is not None, emit=emit, cutout=cutout is not None)

# ---------------------------------------------------------------- textures
def floorboards(name="floor", pal=None):
    """Boards running into the room, so perspective does some of the work."""
    H, W, bw = 256, 256, 9
    val = np.zeros((H, W)); hgt = np.ones((H, W))
    x = 0; i = 0
    while x < W:
        w = min(bw + (i*7 % 3) - 1, W-x)
        if W-(x+w) < 5: w = W-x
        y = -R.randint(0, 80)
        while y < H:
            L = R.randint(58, 118); tone = R.uniform(0.34, 0.66)
            a, b = max(0, y), min(H, y+L)
            if b > a:
                g = noise(H, W, 32, 2, 100+i)[a:b, x:x+w]
                g2 = noise(H, W, 8, 3, 300+i)[a:b, x:x+w]
                val[a:b, x:x+w] = tone + (g-0.5)*0.30 + (g2-0.5)*0.10
                val[a:b, x+1] += 0.10                       # worn edge catches light
                hgt[a:b, x:x+w] = 0.86 + tone*0.2 + (g-0.5)*0.12
                for yy in (a, b-1):
                    if 0 < yy < H-1:
                        val[yy, x:x+w] = 0.02; hgt[yy, x:x+w] = 0.2
                for yy in (a+3, b-4):                       # nails
                    if a < yy < b:
                        val[yy, x+2] = 0.0; val[yy, x+w-3] = 0.0
            y += L
        val[:, x] = 0.0; hgt[:, x] = 0.1
        x += w; i += 1
    tex(name, paint(np.clip(val, 0, 1), OAK if pal is None else pal), hgt, strength=1.1)

def wood(name, pal, seed, lo=0.30, hi=0.62):
    """Plain timber, grain running along u."""
    g = noise(64, 128, 2, 32, seed); g2 = noise(64, 128, 8, 16, seed+1)
    v = lo + (hi-lo)*(0.65*g + 0.35*g2)
    tex(name, paint(v, pal, 0.4), g*0.25, strength=0.8)

def panelling(name="panelling", pal=None):
    """Wainscot: one raised panel to a unit, 32 x 40."""
    H, W = 40, 32
    v = 0.40 + (noise(H, W, 20, 2, 41)-0.5)*0.16; h = np.full((H, W), 0.5)
    def frame(x0, y0, x1, y1, lite, dark, hh):
        v[y0, x0:x1] = dark; v[y0:y1, x0] = dark; v[y1-1, x0:x1] = lite; v[y0:y1, x1-1] = lite
        h[y0:y1, x0:x1] = hh
    frame(4, 5, 28, 35, 0.70, 0.08, 0.25)
    frame(6, 7, 26, 33, 0.10, 0.82, 0.75)
    v[8:32, 7:25] += 0.07
    v[:, 0] = 0.05; h[:, 0] = 0.1; v[:, 1] = 0.62
    tex(name, paint(np.clip(v, 0, 1), WALNUT if pal is None else pal, 0.35), h, strength=1.4)

def wallpaper(name="wallpaper", pal=None):
    """Damask, two tones apart so it is felt before it is seen."""
    S = 32; v = 0.36 + (noise(S, S, 8, 8, 51)-0.5)*0.14
    motif = ["....##....", "...####...", "..##..##..", ".##.##.##.", "##.####.##",
             "##.####.##", ".##.##.##.", "..##..##..", "#..####..#", "##..##..##",
             ".##.##.##.", "..######..", "...####...", "....##...."]
    def stamp(cx, cy):
        for j, row in enumerate(motif):
            for i, c in enumerate(row):
                if c == "#": v[(cy+j-7) % S, (cx+i-5) % S] = 0.66
    stamp(8, 8); stamp(24, 24)
    for y in range(S):
        if y % 8 in (3, 4): v[y, 24 if y < 16 else 8] = 0.60
    tex(name, paint(v, PAPER if pal is None else pal, 0.35))

def brickwork(name="brick", pal=None):
    H, W = 64, 64; v = np.zeros((H, W)); h = np.zeros((H, W))
    for r in range(8):
        off = 0 if r % 2 else 8
        for c in range(4):
            t = R.uniform(0.34, 0.72)
            for y in range(r*8+1, r*8+8):
                for x in range(c*16+1, c*16+16):
                    v[y, (x+off) % W] = t + (0.14 if y == r*8+1 else 0) - (0.12 if y == r*8+7 else 0)
                    h[y, (x+off) % W] = 0.8
    v += (noise(H, W, 2, 2, 61)-0.5)*0.22*(h > 0)
    tex(name, paint(np.clip(v, 0, 1), BRICK if pal is None else pal, 0.4), h, strength=1.3)

def stonework():
    v = 0.52 + (noise(64, 64, 8, 8, 71)-0.5)*0.30 + (noise(64, 64, 2, 2, 72)-0.5)*0.22
    tex("stone", paint(v, STONE, 0.4), v*0.4)

def cloth(name, pal, seed, base=0.5):
    v = base + (noise(32, 32, 4, 4, seed)-0.5)*0.22
    v[::2, ::2] += 0.05
    tex(name, paint(v, pal, 0.4))

def drapes(name="drapes", pal=None):
    """Folds only: the curtain itself is geometry."""
    H, W = 32, 32; x = np.arange(W)
    f = 0.5+0.5*np.sin(x/W*2*math.pi*4+0.6*np.sin(x/W*2*math.pi))
    v = np.tile(0.14+0.66*f, (H, 1)) + (noise(H, W, 8, 2, 81)-0.5)*0.12
    tex(name, paint(np.clip(v, 0, 1), WINE if pal is None else pal, 0.4), np.tile(f, (H, 1)), strength=1.8)

RUG_W, RUG_D = 160, 112
def rug():
    H, W = RUG_D, RUG_W
    img = np.zeros((H, W, 3), np.uint8)
    n = noise(H, W, 4, 4, 91); img[:] = paint(0.42+(n-0.5)*0.25, WINE, 0.4)
    def put(mask, pal, val): img[mask] = paint(val+(n-0.5)*0.22, pal, 0.4)[mask]
    yy, xx = np.mgrid[0:H, 0:W]
    e = np.minimum.reduce([yy, xx, H-1-yy, W-1-xx])
    put((e >= 3) & (e < 15), NAVY, 0.55)
    put((e == 3) | (e == 14), GOLD, 0.55); put(e == 17, GOLD, 0.42)
    along = np.where(np.minimum(yy, H-1-yy) <= np.minimum(xx, W-1-xx), xx, yy)
    d = np.abs(((along+4) % 12)-6) + np.abs(e-9)
    put((e > 4) & (e < 14) & (d <= 3), GOLD, 0.62); put((e > 4) & (e < 14) & (d <= 1), WINE, 0.75)
    cx, cy = (W-1)/2, (H-1)/2
    m = np.abs(xx-cx)/52 + np.abs(yy-cy)/32
    put(m < 1.0, NAVY, 0.45); put((m > 0.93) & (m < 1.0), GOLD, 0.55)
    put(m < 0.66, WINE, 0.62); put((m > 0.60) & (m < 0.66), GOLD, 0.5)
    ang = np.arctan2((yy-cy)*1.35, xx-cx); rad = np.hypot((yy-cy)*1.35, xx-cx)
    pet = rad < 13+5*np.cos(ang*8)
    put(pet, GOLD, 0.60); put(rad < 8, NAVY, 0.5); put(rad < 4, GOLD, 0.8)
    for sx in (-1, 1):
        for sy in (-1, 1):
            q = np.hypot(xx-(cx+sx*(W/2-29)), yy-(cy+sy*(H/2-26)))
            put((q < 8) & (e > 18), GOLD, 0.48); put((q < 5) & (e > 18), WINE, 0.7)
    fringe = (xx < 3) | (xx > W-4)
    put(fringe, CREAM, 0.45); img[fringe & (yy % 3 == 0)] = WINE[0]
    wear = 0.80 + 0.20*noise(H, W, 16, 16, 93)               # trodden, not new
    grey = img.mean(-1, keepdims=True); img = (img*0.82+grey*0.18)*wear[..., None]
    img = np.clip(img, 0, 255).astype(np.uint8)
    tex("rug", img, noise(H, W, 2, 2, 92)*0.5, strength=0.7)

# --- one atlas for everything small
AS = 256                        # the atlas is this many pixels square
ATLAS = np.zeros((AS, AS, 3), np.uint8); ATLAS_A = np.zeros((AS, AS), bool); REG = {}
_cur = [0, 0, 0]
def region(name, rgb, alpha=None):
    h, w = rgb.shape[:2]
    if _cur[0]+w > AS: _cur[0] = 0; _cur[1] += _cur[2]+1; _cur[2] = 0
    x, y = _cur[0], _cur[1]
    assert y+h <= AS, name
    ATLAS[y:y+h, x:x+w] = rgb; ATLAS_A[y:y+h, x:x+w] = True if alpha is None else alpha
    REG[name] = (x, y, w, h); _cur[0] += w+1; _cur[2] = max(_cur[2], h)

def new_atlas(size):
    """Start again, for a room that carries more small things than a study."""
    global AS, ATLAS, ATLAS_A
    AS = size; ATLAS = np.zeros((AS, AS, 3), np.uint8); ATLAS_A = np.zeros((AS, AS), bool)
    REG.clear(); SPINES.clear(); _cur[:] = [0, 0, 0]

SPINES = []
def spines():
    for i in range(30):                                      # book spines
        pal = [WINE, GREEN, NAVY, WALNUT, OAK, CREAM, PAPER, WINE, GREEN, WALNUT][i % 10]
        w, h = R.choice([4, 5, 5, 6, 7]), R.choice([17, 18, 20, 21, 22, 23])
        col = np.linspace(0.62, 0.30, w); v = np.tile(col, (h, 1)); v[:, 0] = 0.40
        v += (np.random.default_rng(900+i).random((h, w))-0.5)*0.10
        a = paint(np.clip(v+(0.16 if pal is NAVY else 0), 0, 1), pal, 0.2)
        trim = CREAM[2] if pal is not CREAM else WINE[2]
        for yy in R.choice([(2, 4), (3, h-4), (2, h-3), (3, 5, h-4)]): a[yy, :] = GOLD[3] if i % 3 else trim
        if w >= 5 and i % 2:
            a[h//2-3:h//2+2, 1:w-1] = trim; a[h//2-1, 2:w-2] = pal[1]
        region(f"spine{i}", a); SPINES.append((f"spine{i}", w, h))
    pg = paint(np.tile(np.array([[0.62, 0.78]]), (8, 8))[:8, :16], CREAM, 0.2); region("pages", pg)

def atlas():
    spines()
    # fire opening glow
    region("soot", paint(0.25+(noise(32, 32, 4, 4, 5)-0.5)*0.5, IRON, 0.4))
    # drawer front with a brass pull
    d = np.full((10, 22), 0.46); d += (noise(10, 22, 2, 11, 6)-0.5)*0.2
    d[0] = d[:, 0] = 0.12; d[-1] = d[:, -1] = 0.78; d[1, 1:-1] = 0.72; d[-2, 1:-1] = 0.22
    a = paint(np.clip(d, 0, 1), WALNUT, 0.3); a[5, 9:13] = GOLD[4]; a[6, 9:13] = GOLD[1]; region("drawer", a)
    # leather blotter
    b = paint(0.5+(noise(20, 34, 4, 4, 8)-0.5)*0.2, GREEN, 0.3); b[0] = b[-1] = GOLD[2]; b[:, 0] = b[:, -1] = GOLD[2]
    region("blotter", b)
    # papers
    for k in range(3):
        p = paint(0.78+(noise(12, 9, 4, 3, 20+k)-0.5)*0.15, CREAM, 0.2)
        for r in range(2, 10, 2): p[r, 1:R.randint(5, 8)] = CREAM[1]
        region(f"sheet{k}", p)
    # framed pictures: a dusk landscape, a frog on a log, a portrait
    def framed(name, inner):
        h, w = inner.shape[:2]; f = np.zeros((h+6, w+6, 3), np.uint8); f[:] = GOLD[2]
        f[0] = f[:, 0] = GOLD[4]; f[-1] = f[:, -1] = GOLD[1]; f[2:-2, 2:-2] = GOLD[0]; f[3:-3, 3:-3] = inner
        region(name, f)
    L = np.zeros((18, 28, 3), np.uint8)
    for y in range(18): L[y] = paint(np.full((1, 28), 0.95-y*0.05), MOON if y < 6 else FIRE, 0.6)[0] if y < 10 else GREEN[1]
    for x in range(28): L[int(8+2*math.sin(x/4)):12, x] = NAVY[2]
    L[12:, :] = paint(0.35+(noise(6, 28, 2, 4, 9)-0.5)*0.5, GREEN, 0.4); L[13:15, 10:18] = MOON[3]
    framed("landscape", L)
    F = np.zeros((14, 14, 3), np.uint8); F[:] = PAPER[2]; F[10:] = MOON[2]; F[9:11, 2:12] = WALNUT[4]
    F[5:9, 5:10] = GREEN[4]; F[4, 5] = F[4, 9] = GREEN[5]; F[5, 5] = F[5, 9] = IRON[0]; F[7, 6:9] = GREEN[2]; framed("frog", F)
    P = np.zeros((24, 18, 3), np.uint8); P[:] = WALNUT[1]; P[5:13, 6:12] = CREAM[2]; P[3:6, 5:13] = IRON[1]
    P[13:, 3:15] = WINE[2]; P[13:16, 7:11] = CREAM[4]; P[8, 7] = P[8, 10] = IRON[0]; P[11, 8:10] = BRICK[2]
    P[5:13, 11] = CREAM[1]; framed("portrait", P)
    # clock
    c = paint(np.full((40, 14), 0.42)+(noise(40, 14, 20, 2, 12)-0.5)*0.2, WALNUT, 0.3)
    yy, xx = np.mgrid[0:40, 0:14]; q = np.hypot(xx-6.5, yy-8.5)
    c[q < 6] = GOLD[2]; c[q < 5] = CREAM[4]; c[5:9, 6] = IRON[0]; c[8, 6:10] = IRON[0]
    for (px, py) in ((6, 4), (7, 4), (6, 13), (7, 13), (2, 8), (11, 8)): c[py, px] = IRON[1]
    c[17:37, 3:11] = IRON[1]; c[18:36, 4:10] = NAVY[1]; c[18:31, 6:8] = GOLD[2]; c[30:34, 5:9] = GOLD[4]
    c[33, 5:9] = GOLD[2]; c[0] = c[:, 0] = WALNUT[5]; c[:, -1] = c[-1] = WALNUT[0]; region("clock", c)
    # globe face, vase, cushion, jigsaw tray
    g = np.zeros((14, 14, 3), np.uint8); ga = np.zeros((14, 14), bool); q = np.hypot(*(np.mgrid[0:14, 0:14]-6.5))
    ga[q < 7] = True; g[:] = MOON[2]; ln = noise(14, 14, 4, 4, 33) > 0.52; g[ln] = GREEN[4]; g[:, 9:] = (g[:, 9:]*0.7).astype(np.uint8)
    g[2:4, 3:6] = MOON[4]; region("globe", g, ga)
    j = np.zeros((20, 28, 3), np.uint8); j[:] = WALNUT[2]
    cols = [MOON[3], MOON[4], GREEN[4], WINE[4], GOLD[3], CREAM[3]]
    for r in range(4):
        for k in range(6):
            if (r, k) in ((1, 3), (2, 4), (3, 5), (0, 5), (2, 5)): continue
            base = cols[(r*2+k) % 6]; j[1+r*4+1:1+r*4+5, 2+k*4:2+k*4+4] = base
            j[1+r*4+4, 2+k*4:2+k*4+4] = (base*0.7).astype(np.uint8); j[1+r*4+1:1+r*4+5, 2+k*4+3] = (base*0.8).astype(np.uint8)
    j[0] = j[:, 0] = WALNUT[5]; j[-1] = j[:, -1] = WALNUT[0]; region("jigsaw", j)
    # potted fern, cut out
    fern = np.zeros((34, 30, 3), np.uint8); fa = np.zeros((34, 30), bool)
    for k in range(15):
        ang = math.pi*(0.06+0.88*k/14); ln_ = 15+3*math.sin(k*2.1)
        for s in np.linspace(0, 1, 40):
            x = 15+math.cos(ang)*ln_*s; y = 21-math.sin(ang)*ln_*s*1.15+9*s*s*abs(math.cos(ang))
            for o in (-1, 0, 1):
                yy_, xx_ = int(y+o*(1-s)), int(x)
                if 0 <= yy_ < 34 and 0 <= xx_ < 30:
                    fern[yy_, xx_] = GREEN[min(5, 2+int(3*s)+(1 if o < 0 else 0))]; fa[yy_, xx_] = True
    fern[21:33, 9:21] = paint(np.tile(np.linspace(0.75, 0.35, 12), (12, 1)), BRICK, 0.2); fa[21:33, 10:20] = True; fa[21:24, 9:21] = True
    fern[23, 9:21] = BRICK[1]; region("fern", fern, fa)
    b = np.zeros((38, 56, 3), np.uint8); b[:] = OAK[3]; b[noise(38, 56, 1, 1, 77) > .6] = OAK[4]                  # the case board
    b[0:2] = b[-2:] = WALNUT[4]; b[:, 0:2] = b[:, -2:] = WALNUT[4]; b[0] = WALNUT[6]
    b[7:31, 15:41] = CREAM[2]; m = noise(38, 56, 7, 7, 78) > .5; mm = np.zeros((38, 56), bool); mm[8:30, 16:40] = m[8:30, 16:40]; b[mm] = CREAM[1]; b[18:20, 16:40] = MOON[3]; b[8:30, 27] = CREAM[3]
    for (x, y, w, h, c) in ((4, 5, 8, 9, CREAM[3]), (5, 20, 7, 11, MOON[4]), (45, 4, 7, 9, CREAM[4]), (44, 18, 9, 7, GOLD[4]), (46, 28, 6, 7, CREAM[2])):
        b[y:y+h, x:x+w] = c; b[y+h-1, x:x+w] = (c*.7).astype(np.uint8); b[y+2:y+h-2:2, x+1:x+w-2] = (c*.6).astype(np.uint8)
    pins = ((8, 5), (8, 21), (48, 5), (48, 19), (49, 29), (22, 12), (33, 24), (28, 17))
    for (i, j) in ((0, 5), (5, 7), (7, 2), (1, 7), (7, 3), (6, 4), (0, 1)):
        (x0, y0), (x1, y1) = pins[i], pins[j]
        for t in np.linspace(0, 1, 70): b[int(round(y0+(y1-y0)*t)), int(round(x0+(x1-x0)*t))] = WINE[4]
    for (x, y) in pins: b[y, x] = WINE[5]; b[y+1, x] = WINE[2]
    region("caseboard", b)
    region("ember", paint(np.clip(0.35+(noise(8, 24, 2, 3, 44)-0.4)*1.2, 0, 1), FIRE, 0.6))
    tex("atlas", ATLAS, cutout=ATLAS_A)

def view():
    """What the window looks out on: a moon, a hill, firs and falling snow."""
    H, W = 72, 48; v = np.linspace(0.30, 0.62, H)[:, None]*np.ones((1, W)); yy, xx = np.mgrid[0:H, 0:W]
    v += np.clip(1-np.hypot(xx-33, yy-17)/26, 0, 1)*0.32
    img = paint(np.clip(v, 0, 1), MOON, 0.7)
    q = np.hypot(xx-33, yy-17); img[q < 7] = (255, 252, 232); img[(q < 7) & (np.hypot(xx-30, yy-15) < 2)] = (226, 226, 214)
    hill = 50+4*np.sin(xx/9.0); img[yy > hill] = MOON[4]; img[yy > hill+3] = MOON[5]
    for tx, ty, s in ((6, 58, 20), (14, 56, 14), (41, 60, 22), (26, 55, 10)):
        for r in range(s):
            w = int((r % 6+1)*0.55+r*0.20); y = ty-s+r
            img[y, max(0, tx-w):min(W, tx+w+1)] = MOON[0] if r % 6 > 1 else MOON[4]
    # Sixteen frames of snow. Every flake falls a whole number of windows in
    # that time, so the last frame runs into the first and it never stops.
    N = 16; sr = np.random.default_rng(3); strip = np.concatenate([img]*N, 1)
    for _ in range(58):
        y0, x0, near, ph = sr.integers(0, H), sr.integers(0, W), sr.random() < .3, sr.random()*6.28
        for f in range(N):
            y = int(y0+f*H/N*(2 if near else 1)) % H; x = int(x0+(2 if near else 1)*math.sin(f/N*2*math.pi+ph)) % W
            strip[y, f*W+x] = (255, 255, 255) if near else (214, 230, 250)
            if near: strip[(y+1) % H, f*W+x] = (232, 240, 252)
    tex("view", strip, emit=1.0)

def flames():
    """Eight frames of hearth fire in a strip."""
    N, W, H = 8, 32, 28; strip = np.zeros((H, W*N, 3), np.uint8); al = np.zeros((H, W*N), bool)
    yy, xx = np.mgrid[0:H, 0:W]
    for f in range(N):
        t = f/N*2*math.pi; top = np.zeros(W)
        for c, w, a, p in ((9, 5.5, 15, 0), (16, 6.5, 24, 2.1), (23, 5.5, 17, 4.2), (13, 4, 19, 1.1), (20, 4, 20, 3.3)):
            sway = 1.5*math.sin(t+p); amp = a*(0.82+0.18*math.sin(t*2+p*1.7))
            top = np.maximum(top, amp*np.exp(-((np.arange(W)-c-sway)/w)**2*1.6))
        rel = (H-1-yy)/np.maximum(top[None, :], 0.01); m = rel < 1
        heat = np.clip(1.08-rel*0.85-np.abs(xx-16)/34, 0, 1)
        fr = paint(heat, FIRE, 0.5); strip[:, f*W:(f+1)*W][m] = fr[m]; al[:, f*W:(f+1)*W] = m
    tex("flames", strip, emit=2.2, cutout=al)

def clues():
    """The three things to find, drawn at 32 to the unit."""
    S = 32; sheet = np.zeros((S, S*3, 4), np.uint8)
    def px(i, x0, y0, x1, y1, c): sheet[y0:y1, i*S+x0:i*S+x1] = (*[int(v) for v in c], 255)
    # 0: a birthday card, standing open. 28 high so it clears the desk.
    px(0, 5, 10, 27, 31, IRON[1]); px(0, 6, 11, 16, 30, CREAM[3]); px(0, 16, 11, 26, 30, CREAM[4]); px(0, 15, 11, 17, 30, CREAM[1])
    px(0, 6, 11, 26, 12, CREAM[5]); px(0, 6, 29, 26, 30, CREAM[1])
    px(0, 18, 20, 25, 25, WINE[4]); px(0, 18, 20, 25, 21, CREAM[5]); px(0, 18, 23, 25, 24, WINE[3])       # cake
    for k, c in ((19, MOON[3]), (21, GOLD[3]), (23, GREEN[4])): px(0, k, 17, k+1, 20, c); px(0, k, 15, k+1, 17, FIRE[3])
    for yy in (15, 18, 21, 24): px(0, 8, yy, 14 if yy != 24 else 11, yy+1, WALNUT[3])
    # 1: a jigsaw box with no lid, pieces heaped inside
    px(1, 2, 12, 30, 31, IRON[0]); px(1, 3, 13, 29, 20, WALNUT[1])
    q = random.Random(5); cols = [MOON[3], MOON[4], GREEN[4], GREEN[3], WINE[4], GOLD[3], CREAM[3], BRICK[4]]
    for _ in range(46):
        x, y = q.randrange(4, 26), q.randrange(10, 18); c = q.choice(cols); px(1, x, y, x+3, y+2, c); px(1, x, y+2, x+3, y+3, c*0.6)
        if q.random() < 0.5: px(1, x+1, y-1, x+2, y, c)
    px(1, 3, 20, 29, 30, NAVY[3]); px(1, 3, 20, 29, 21, NAVY[4]); px(1, 3, 29, 29, 30, NAVY[1]); px(1, 7, 22, 25, 28, CREAM[3]); px(1, 7, 27, 25, 28, CREAM[1])
    for k, c in enumerate((WINE[4], GOLD[3], GREEN[4])): px(1, 9+k*5, 23, 13+k*5, 26, c); px(1, 10+k*5, 22, 12+k*5, 23, c)
    # 2: a pinned note on a cork board
    px(2, 0, 3, 32, 30, WALNUT[1]); px(2, 1, 4, 31, 29, WALNUT[4]); px(2, 1, 4, 31, 5, WALNUT[6]); px(2, 3, 6, 29, 27, OAK[4])
    for _ in range(60): x, y = q.randrange(3, 29), q.randrange(6, 27); px(2, x, y, x+1, y+1, OAK[q.choice([3, 5])])
    px(2, 10, 9, 23, 25, OAK[1]); px(2, 9, 8, 22, 24, CREAM[4]); px(2, 9, 23, 22, 24, CREAM[2])
    for yy in (12, 14, 16, 18, 20): px(2, 11, yy, q.randrange(17, 21), yy+1, WALNUT[2])
    px(2, 14, 7, 17, 10, WINE[4]); px(2, 14, 7, 15, 8, WINE[5])
    px(2, 4, 8, 8, 13, CREAM[2]); px(2, 24, 17, 28, 23, MOON[4]); px(2, 24, 8, 28, 12, GOLD[4]); px(2, 5, 17, 8, 23, CREAM[3])
    for (x, y) in ((5, 8), (25, 17), (25, 8), (6, 17)): px(2, x, y, x+1, y+1, WINE[4])
    for i, name in enumerate(("clue_card", "clue_box", "clue_note")):
        Image.fromarray(sheet[:, i*S:(i+1)*S]).save(OUT/f"{name}.png")

def solids():
    tex("brass", paint(0.52+(noise(32, 32, 8, 2, 13)-0.5)*0.4, GOLD, 0.4))
    tex("iron", paint(0.5+(noise(32, 32, 4, 4, 14)-0.5)*0.3, IRON, 0.4))
    tex("wax", paint(0.8+(noise(16, 16, 4, 4, 15)-0.5)*0.2, CREAM, 0.3))
    tex("glow", np.full((8, 8, 3), (255, 190, 104), np.uint8), emit=2.1)
    tex("shade", paint(np.linspace(0.95, 0.55, 16)[:, None]*np.ones((1, 16)), GREEN, 0.4), emit=0.30)
    tex("plaster", paint(0.42+(noise(32, 32, 8, 8, 16)-0.5)*0.2, WALNUT, 0.3))

# ---------------------------------------------------------------- geometry
HALOS = []                      # every flame, found as it is built
GROUPS = []; OCC = []          # OCC: world boxes that block light, and whose they are
OWNER = []
class Group:
    def __init__(s, name, x=0, z=0, turn=0):
        s.name, s.x, s.z, s.turn = name, x, z, turn
        s.quads = {}; s.solids = []; GROUPS.append(s)
    def place(s, p):
        x, y, z = p; c, n = [(1, 0), (0, 1), (-1, 0), (0, -1)][s.turn]
        return (x*c+z*n+s.x, y, -x*n+z*c+s.z)
    def way(s, d):
        x, y, z = d; c, n = [(1, 0), (0, 1), (-1, 0), (0, -1)][s.turn]
        return (x*c+z*n, y, -x*n+z*c)
    def quad(s, t, pts, nrm, uvs, cut=0):
        """pts: bottom-left, bottom-right, top-right, top-left as seen."""
        if cut:
            U = max(1, math.ceil(math.dist(pts[0], pts[1])/cut)); V = max(1, math.ceil(math.dist(pts[0], pts[3])/cut))
        else: U = V = 1
        P = np.array(pts, float); T = np.array(uvs, float)
        def at(A, u, v): return A[0]*(1-u)*(1-v)+A[1]*u*(1-v)+A[2]*u*v+A[3]*(1-u)*v
        for i in range(U):
            for j in range(V):
                cs = ((i/U, j/V), ((i+1)/U, j/V), ((i+1)/U, (j+1)/V), (i/U, (j+1)/V))
                s.quads.setdefault(t, []).append(([s.place(at(P, *c)) for c in cs], s.way(nrm), [tuple(at(T, *c)) for c in cs]))
    def box(s, t, cx, y0, cz, w, h, d, front=None, top=None, side=None, grain="x", occ=True, cut=0, skip=""):
        """A box standing on y0. front/top/side may name an atlas region."""
        x0, x1, z0, z1, y1 = cx-w/2, cx+w/2, cz-d/2, cz+d/2, y0+h
        if t == "glow":
            p = s.place((cx, y0+h/2, cz)); HALOS.append(dict(g=s.name, x=round(p[0], 3), y=round(p[1], 3), z=round(p[2], 3), r=round(.34+2.4*min(max(w, d), h), 3)))
        W, H = TEX[t]["w"], TEX[t]["h"]; ox, oy = R.randrange(W), R.randrange(H)
        def uv(a, b, vertical):
            if ("y" in grain) == vertical: return [((ox+u*PPU)/W, (oy+v*PPU)/H) for u, v in ((0, 0), (a, 0), (a, b), (0, b))]
            return [((ox+v*PPU)/W, (oy+u*PPU)/H) for u, v in ((0, 0), (a, 0), (a, b), (0, b))]
        def face(tag, pts, n, a, b, reg, vertical):
            if tag in skip: return
            if reg:
                rx, ry, rw, rh = REG[reg]; A = AS
                s.quad("atlas", pts, n, [(rx/A, 1-(ry+rh)/A), ((rx+rw)/A, 1-(ry+rh)/A), ((rx+rw)/A, 1-ry/A), (rx/A, 1-ry/A)])
            else: s.quad(t, pts, n, uv(a, b, vertical), cut)
        face("f", [(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0)], (0, 0, -1), w, h, front, "y" in grain)
        face("t", [(x0, y1, z0), (x1, y1, z0), (x1, y1, z1), (x0, y1, z1)], (0, 1, 0), w, d, top, False)
        face("l", [(x0, y0, z1), (x0, y0, z0), (x0, y1, z0), (x0, y1, z1)], (-1, 0, 0), d, h, side, "y" in grain)
        face("r", [(x1, y0, z0), (x1, y0, z1), (x1, y1, z1), (x1, y1, z0)], (1, 0, 0), d, h, side, "y" in grain)
        if "b" in skip or s.turn: pass
        if s.turn or "k" in grain: face("k", [(x1, y0, z1), (x0, y0, z1), (x0, y1, z1), (x1, y1, z1)], (0, 0, 1), w, h, None, False)
        if occ:
            a, b = s.place((x0, y0, z0)), s.place((x1, y1, z1))
            OCC.append((min(a[0], b[0]), y0, min(a[2], b[2]), max(a[0], b[0]), y1, max(a[2], b[2]))); OWNER.append(s.name)
    def card(s, reg, cx, y0, z, t="atlas"):
        rx, ry, rw, rh = REG[reg]; w, h, A = rw/PPU, rh/PPU, AS
        s.quad(t, [(cx-w/2, y0, z), (cx+w/2, y0, z), (cx+w/2, y0+h, z), (cx-w/2, y0+h, z)], (0, 0, -1),
               [(rx/A, 1-(ry+rh)/A), ((rx+rw)/A, 1-(ry+rh)/A), ((rx+rw)/A, 1-ry/A), (rx/A, 1-ry/A)])
    def flat(s, reg, cx, y, cz):
        rx, ry, rw, rh = REG[reg]; w, h, A = rw/PPU, rh/PPU, AS
        s.quad("atlas", [(cx-w/2, y, cz-h/2), (cx+w/2, y, cz-h/2), (cx+w/2, y, cz+h/2), (cx-w/2, y, cz+h/2)], (0, 1, 0),
               [(rx/A, 1-(ry+rh)/A), ((rx+rw)/A, 1-(ry+rh)/A), ((rx+rw)/A, 1-ry/A), (rx/A, 1-ry/A)])
    def solid(s, cx, cz, w, d, h=1.1):
        a, b = s.place((cx-w/2, 0, cz-d/2)), s.place((cx+w/2, 0, cz+d/2))
        s.solids.append(((a[0]+b[0])/2, h/2, (a[2]+b[2])/2, abs(a[0]-b[0]), h, abs(a[2]-b[2])))

def books(g, x0, x1, y, z, depth=0.24, tall=0.62, gaps=True):
    x = x0
    while x < x1-0.10:
        if gaps and R.random() < 0.07: x += R.choice([0.10, 0.18, 0.28]); continue
        n, w, h = R.choice(SPINES); w /= PPU; h = min(h/PPU*R.choice([1, 1, 0.94]), tall)
        if x+w > x1: break
        zz = z+R.choice([0, 0, 0.03, 0.05])
        g.box("wood_dark", x+w/2, y, zz, w-0.004, h, depth, front=n, top="pages", occ=False); x += w

def bookcase(name, x, z, w, h, turn=0, shelves=4, d=0.42, plinth=0.16):
    g = Group(name, x, z, turn); t = 0.07
    g.box("walnut", 0, 0, 0.02, w+0.06, plinth, d+0.04, cut=0.4)
    g.box("walnut", -w/2+t/2, plinth, 0.02, t, h-plinth, d, grain="y"); g.box("walnut", w/2-t/2, plinth, 0.02, t, h-plinth, d, grain="y")
    g.quad("wood_dark", [(-w/2, plinth, d/2-0.02), (w/2, plinth, d/2-0.02), (w/2, h, d/2-0.02), (-w/2, h, d/2-0.02)], (0, 0, -1),
           [(0, 0), (w/4, 0), (w/4, h/2), (0, h/2)], 0.3)
    step = (h-plinth-t)/shelves
    for i in range(shelves+1):
        y = plinth+i*step
        g.box("walnut", 0, y, 0.02, w-2*t, 0.05, d-0.02, cut=0.4)
        if i == shelves: break
        books(g, -w/2+t+0.02, w/2-t-0.02, y+0.05, 0.02, tall=step-0.10)
    g.box("walnut", 0, h, 0, w+0.14, 0.09, d+0.12); g.box("walnut", 0, h+0.09, 0, w+0.22, 0.05, d+0.18)
    g.solid(0, 0, w, d+0.04); return g

RW, RD, WH = 11, 8, 4.0
def shell():
    g = Group("floor_kit")
    x0, x1, z0, z1 = -0.5, 10.5, -4.5, 7.5
    g.quad("floor", [(x0, 0, z0), (x1, 0, z0), (x1, 0, z1), (x0, 0, z1)], (0, 1, 0), [(0, 0), (11/8, 0), (11/8, 12/8), (0, 12/8)], 0.25)
    def wall(name, L, turn, x, z):
        g = Group(name, x, z, turn); a, b = -L/2, L/2
        def band(t, y0, y1, zz, cut=0.33):
            W, H = TEX[t]["w"]/PPU, TEX[t]["h"]/PPU
            g.quad(t, [(a, y0, zz), (b, y0, zz), (b, y1, zz), (a, y1, zz)], (0, 0, -1),
                   [(0, 0), (L/W, 0), (L/W, (y1-y0)/H), (0, (y1-y0)/H)], cut)
        band("wallpaper", 1.30, WH, 0); band("panelling", 0.14, 1.30, -0.05)
        g.box("walnut", 0, 0, -0.06, L, 0.16, 0.10, cut=0.5, occ=False)
        g.box("walnut", 0, 1.28, -0.07, L, 0.08, 0.14, cut=0.5, occ=False); g.box("walnut", 0, 1.36, -0.05, L, 0.03, 0.09, occ=False)
        g.box("walnut", 0, WH-0.34, -0.03, L, 0.06, 0.06, occ=False)
        g.box("walnut", 0, WH-0.16, -0.09, L, 0.16, 0.18, cut=0.5, occ=False); g.box("walnut", 0, WH, -0.12, L, 0.06, 0.26, occ=False)
    wall("wall_back", 11, 0, 5, 7.5); wall("wall_left", 12, 3, -0.5, 1.5); wall("wall_right", 12, 1, 10.5, 1.5)

def furnish():
    # rug, under everything
    g = Group("rug_kit", 5, 3.3); w, d = RUG_W/PPU, RUG_D/PPU
    g.quad("rug", [(-w/2, .012, -d/2), (w/2, .012, -d/2), (w/2, .012, d/2), (-w/2, .012, d/2)], (0, 1, 0), [(0, 0), (1, 0), (1, 1), (0, 1)], 0.25)

    # timber: beams across the wall head with braces, as in the reference
    g = Group("beams_kit")
    for bx in (0.62, 3.0, 6.12, 7.92, 10.3):
        g.box("walnut", bx, 0.0, 7.40, 0.18, WH-0.10, 0.16, grain="y", cut=0.5, occ=False)
        g.box("walnut", bx, WH-0.62, 7.22, 0.16, 0.34, 0.28, occ=False)      # corbel
    for lx, lz, drop in ((2.95, 5.0, 0.95), (7.9, 5.0, 1.05)):      # lanterns on chains
        g.box("iron", lx, WH-drop, lz, 0.025, drop-0.05, 0.025, occ=False); g.box("iron", lx, WH-drop-0.06, lz, 0.22, 0.05, 0.22, occ=False)
        g.box("glow", lx, WH-drop-0.27, lz, 0.13, 0.21, 0.13, occ=False); g.box("iron", lx, WH-drop-0.32, lz, 0.22, 0.05, 0.22, occ=False)
        for ox in (-.09, .09):
            for oz in (-.09, .09): g.box("iron", lx+ox, WH-drop-0.27, lz+oz, 0.025, 0.21, 0.025, occ=False)
    # Papers somebody dropped, but only three and all by the furniture. The
    # reference scatters them across the floor; in a game about noticing
    # things, a page in the open that does nothing when you examine it is a
    # lie the room tells the player.
    g = Group("papers_kit"); q = random.Random(21)
    for k, (px, pz) in enumerate(((3.55, 5.75), (6.35, 5.62), (1.05, 6.45))):
        rx, ry, rw, rh = REG[f"sheet{k % 3}"]; a = q.uniform(0, 6.28); w, h = rw/PPU*.8, rh/PPU*.8; y = 0.022+k*0.0006
        pt = lambda u, v: (px+u*math.cos(a)-v*math.sin(a), y, pz+u*math.sin(a)+v*math.cos(a))
        g.quad("atlas", [pt(-w/2, -h/2), pt(w/2, -h/2), pt(w/2, h/2), pt(-w/2, h/2)], (0, 1, 0), [(rx/256, 1-(ry+rh)/256), ((rx+rw)/256, 1-(ry+rh)/256), ((rx+rw)/256, 1-ry/256), (rx/256, 1-ry/256)])

    # window: a night outside, and the only cool light in the room
    g = Group("Window", 2.0, 7.44); W, H = 1.5, 2.25; y = 1.02
    # what it looks out on is a strip of frames, so the builder hangs it
    for xx in (-W/2, W/2): g.box("walnut", xx, y-0.05, -0.08, 0.11, H+0.1, 0.20, grain="y")
    g.box("walnut", 0, y+H, -0.08, W+0.2, 0.12, 0.22); g.box("walnut", 0, y-0.10, -0.12, W+0.3, 0.09, 0.34)
    for xx in (-0.25, 0.25): g.box("walnut", xx, y, -0.03, 0.045, H, 0.05, grain="y", occ=False)
    for yy in (0.56, 1.12, 1.68): g.box("walnut", 0, y+yy, -0.03, W, 0.045, 0.05, occ=False)
    g.box("brass", 0, y+H+0.24, -0.20, W+1.0, 0.05, 0.05)
    for sx in (-1, 1):
        for k in range(5):                       # folds with real depth
            g.box("drapes", sx*(W/2+0.02+k*0.095), 0.30, -0.18+(0.05 if k % 2 else 0), 0.10, y+H-0.06, 0.12, grain="y", occ=k in (0, 4))
        g.box("brass", sx*(W/2+0.21), 1.35, -0.23, 0.46, 0.05, 0.13, occ=False)
    # window seat
    g = Group("WindowSeat", 2.0, 6.98); g.box("walnut", 0, 0, 0.05, 1.46, 0.42, 0.52, front=None, cut=0.4)
    for sx in (-0.36, 0.36): g.box("panelling", sx, 0.05, -0.215, 0.62, 0.32, 0.02, occ=False)
    g.box("wine", 0, 0.42, 0.04, 1.42, 0.12, 0.52); g.box("green", -0.50, 0.54, 0.16, 0.34, 0.28, 0.14); g.box("gold", -0.24, 0.54, 0.18, 0.26, 0.22, 0.12)
    g.box("wood_dark", 0.38, 0.54, 0.0, 0.30, 0.06, 0.22, top="pages", occ=False); g.solid(0, 0.05, 1.46, 0.52)

    bookcase("Bookcase_a", 3.72, 7.20, 1.10, 3.05); bookcase("Bookcase_b", 5.30, 7.20, 1.10, 3.05)
    g = Group("Clock", 4.51, 7.36); rx = REG["clock"]
    g.box("walnut", 0, 1.62, 0, rx[2]/PPU, rx[3]/PPU, 0.18, front="clock"); g.box("walnut", 0, 1.62+rx[3]/PPU, 0, 0.54, 0.07, 0.24); g.box("walnut", 0, 1.69+rx[3]/PPU, 0, 0.34, 0.07, 0.20)
    g = Group("ClockTable", 4.51, 7.22); g.box("walnut", 0, 0.66, 0, 0.42, 0.05, 0.36)
    for sx in (-.17, .17):
        for sz in (-.14, .14): g.box("walnut", sx, 0, sz, 0.05, 0.66, 0.05, grain="y")
    g.card("globe", 0, 0.80, -0.02); g.box("brass", 0, 0.71, 0, 0.20, 0.04, 0.16); g.box("brass", 0, 0.75, 0, 0.05, 0.08, 0.05)

    # the wall the note hangs on: kept clear, and lit, because it is a clue
    g = Group("Sconces", 7.0, 7.42)
    for sx in (-0.80, 0.80):
        g.box("brass", sx, 1.78, 0, 0.10, 0.24, 0.05); g.box("brass", sx, 1.84, -0.10, 0.05, 0.05, 0.20); g.box("wax", sx, 1.89, -0.18, 0.07, 0.17, 0.07)
        g.box("glow", sx, 2.07, -0.18, 0.05, 0.09, 0.05, occ=False)
    r = REG["caseboard"]; g.box("walnut", 0, 2.20, 0.0, r[2]/PPU*.86, r[3]/PPU*.86, 0.07, front="caseboard")

    # fireplace: brick breast, stone surround, a real opening with a fire in it
    g = Group("Fireplace", 9.0, 7.12); bw = 2.0; d = 0.62
    g.box("brick", -0.79, 0, 0.0, 0.42, 1.12, d, cut=0.3); g.box("brick", 0.79, 0, 0.0, 0.42, 1.12, d, cut=0.3)
    g.box("brick", 0, 1.12, 0.04, bw, WH-1.12, d-0.08, cut=0.35)
    g.quad("atlas", [(-0.6, 0, 0.28), (0.6, 0, 0.28), (0.6, 1.12, 0.28), (-0.6, 1.12, 0.28)], (0, 0, -1),
           [((REG["soot"][0]+u*32)/256, 1-(REG["soot"][1]+32-v*32)/256) for u, v in ((0, 0), (1, 0), (1, 1), (0, 1))])
    g.box("stone", -0.62, 0, -0.06, 0.16, 1.06, d); g.box("stone", 0.62, 0, -0.06, 0.16, 1.06, d); g.box("stone", 0, 0.96, -0.06, 1.40, 0.18, d)
    g.box("walnut", 0, 1.16, -0.12, 2.24, 0.11, d+0.22, cut=0.4); g.box("walnut", 0, 1.10, -0.10, 2.10, 0.07, d+0.12)
    g.box("stone", 0, 0, -0.52, 2.16, 0.07, 0.62, cut=0.3)
    for k, (lx, ly, lz) in enumerate(((-0.02, 0.10, -0.05), (0.05, 0.10, 0.10), (0.0, 0.21, 0.02))): g.box("wood_dark", lx, ly, lz, 0.74-0.1*k, 0.12, 0.13, occ=False)
    g.box("flames_ember", 0, 0.02, 0.02, 0.86, 0.08, 0.36, occ=False) if "flames_ember" in TEX else None
    for sx in (-0.42, 0.42): g.box("iron", sx, 0, -0.16, 0.05, 0.34, 0.05); g.box("brass", sx, 0.34, -0.16, 0.08, 0.08, 0.08)
    r = REG["portrait"]; g.box("brass", 0, 1.80, -0.30, r[2]/PPU, r[3]/PPU, 0.06, front="portrait")
    for sx, hh in ((-0.82, 0.30), (-0.68, 0.20), (0.80, 0.26)):
        g.box("brass", sx, 1.27, -0.20, 0.13, 0.04, 0.13); g.box("wax", sx, 1.31, -0.20, 0.07, hh, 0.07); g.box("glow", sx, 1.32+hh, -0.20, 0.045, 0.09, 0.045, occ=False)
    books(g, 0.28, 0.66, 1.27, -0.18, depth=0.20, gaps=False)
    g.solid(0, 0, 2.0, 0.66); g.solid(0, -0.45, 2.0, 0.42)          # waist high to him: low enough and he climbs it
    g = Group("LogBasket", 7.72, 6.95); g.box("wood_dark", 0, 0, 0, 0.42, 0.26, 0.36)
    for k in range(4): g.box("oak", -0.13+k*0.09, 0.22+(k % 2)*0.05, 0, 0.08, 0.10, 0.44)
    g.solid(0, 0, 0.42, 0.36)

    # the desk, which is where the case starts
    g = Group("Desk", 5.0, 4.72)
    g.box("walnut", 0, 0.80, 0, 1.92, 0.09, 0.92, cut=0.35)
    for sx in (-0.68, 0.68):
        g.box("walnut", sx, 0.06, 0.02, 0.50, 0.74, 0.78, grain="y"); g.box("wood_dark", sx, 0, 0.02, 0.54, 0.07, 0.82)
        for k in range(2):
            rr = REG["drawer"]; ww, hh = rr[2]/PPU*0.66, rr[3]/PPU
            g.quad("atlas", [(sx-ww/2, .13+k*.34, -0.375), (sx+ww/2, .13+k*.34, -0.375), (sx+ww/2, .13+k*.34+hh, -0.375), (sx-ww/2, .13+k*.34+hh, -0.375)], (0, 0, -1),
                   [(rr[0]/256, 1-(rr[1]+rr[3])/256), ((rr[0]+rr[2])/256, 1-(rr[1]+rr[3])/256), ((rr[0]+rr[2])/256, 1-rr[1]/256), (rr[0]/256, 1-rr[1]/256)])
    g.box("wood_dark", 0, 0.30, 0.30, 0.90, 0.50, 0.05)
    g.flat("blotter", 0, 0.896, -0.10); g.flat("sheet0", -0.72, 0.897, -0.22); g.flat("sheet1", -0.56, 0.900, -0.10); g.flat("sheet2", 0.44, 0.898, 0.28)
    # banker's lamp
    g.box("brass", 0.72, 0.89, 0.14, 0.24, 0.04, 0.16); g.box("brass", 0.72, 0.93, 0.18, 0.04, 0.36, 0.04); g.box("shade", 0.72, 1.24, 0.10, 0.46, 0.13, 0.20); g.box("glow", 0.72, 1.22, 0.10, 0.36, 0.03, 0.12, occ=False)
    g.box("navy", -0.70, 0.89, 0.24, 0.12, 0.11, 0.12); g.box("wax", -0.68, 1.00, 0.24, 0.03, 0.22, 0.03, occ=False)
    for k in range(3): g.box("wood_dark", -0.38+0.02*(k % 2), 0.89+k*0.07, 0.30, 0.34, 0.07, 0.24, front=f"spine{(k*7+3) % 30}", top=None, occ=False)
    g.solid(0, 0, 1.70, 0.74)

    def armchair(name, x, z, turn, t):
        g = Group(name, x, z, turn)     # faces -z before turning
        g.box(t, 0, 0.14, 0, 0.62, 0.26, 0.60); g.box(t, 0, 0.40, -0.04, 0.46, 0.10, 0.50); g.box(t, 0, 0.40, 0.26, 0.66, 0.66, 0.14)
        for sx in (-.31, .31): g.box(t, sx, 0.30, 0.0, 0.13, 0.36, 0.60); g.box(t, sx*0.98, 0.62, 0.20, 0.12, 0.34, 0.14)
        for sx in (-.26, .26):
            for sz in (-.24, .24): g.box("wood_dark", sx, 0, sz, 0.07, 0.14, 0.07)
        g.solid(0, 0, 0.58, 0.56)
    armchair("Armchair_fire", 9.55, 4.55, 1, "wine")
    # desk chair, pushed back
    g = Group("Chair", 5.0, 3.35, 2); g.box("walnut", 0, 0.40, 0, 0.48, 0.07, 0.46); g.box("green", 0, 0.47, 0, 0.40, 0.05, 0.38)
    for sx in (-.2, .2):
        for sz in (-.19, .19): g.box("walnut", sx, 0, sz, 0.06, 0.40, 0.06, grain="y")
        g.box("walnut", sx, 0.47, 0.20, 0.06, 0.60, 0.06, grain="y")
    g.box("walnut", 0, 0.92, 0.20, 0.46, 0.15, 0.06); g.box("walnut", 0, 0.70, 0.20, 0.40, 0.07, 0.04); g.solid(0, 0, 0.46, 0.44)

    # left wall: more books, a fern, and a table somebody is using
    bookcase("Bookcase_left", -0.24, 4.30, 2.1, 2.55, turn=3, shelves=3)
    g = Group("Fern", 0.30, 6.35); g.box("walnut", 0, 0, 0, 0.36, 0.56, 0.36, grain="y"); g.box("walnut", 0, 0.56, 0, 0.44, 0.05, 0.44); g.card("fern", 0, 0.60, 0.02); g.solid(0, 0, 0.40, 0.40)
    g = Group("PuzzleTable", 1.75, 4.55); g.box("oak", 0, 0.60, 0, 1.14, 0.07, 0.82, cut=0.3)
    for sx in (-.48, .48):
        for sz in (-.33, .33): g.box("oak", sx, 0, sz, 0.08, 0.60, 0.08, grain="y")
    g.flat("jigsaw", -0.02, 0.676, 0.02); g.box("brass", 0.46, 0.67, 0.26, 0.11, 0.03, 0.11); g.box("wax", 0.46, 0.70, 0.26, 0.06, 0.17, 0.06); g.box("glow", 0.46, 0.88, 0.26, 0.04, 0.08, 0.04, occ=False)
    for px, pz, c in ((-.44, -.30, "wine"), (.24, -.33, "navy"), (.38, -.22, "gold"), (-.30, .34, "green")): g.box(c, px, 0.67, pz, 0.07, 0.03, 0.07, occ=False)
    g.solid(0, 0, 1.00, 0.68)
    # books that never made it to a shelf
    def stack(name, x, z, n, seed):
        g = Group(name, x, z); q = random.Random(seed); y = 0
        for k in range(n):
            h = q.choice([0.08, 0.10, 0.11]); cx, cz = q.uniform(-.04, .04), q.uniform(-.03, .03); w, d = q.uniform(.34, .42), q.uniform(.26, .30)
            c = q.choice(["wine", "green", "navy", "oak", "walnut", "wine"])
            g.box(c, cx, y, cz, w, 0.02, d, occ=False); g.box("wax", cx, y+0.02, cz, w-0.03, h-0.04, d-0.03, occ=False)
            g.box(c, cx, y+h-0.02, cz, w, 0.02, d, occ=k == n-1); g.box(c, cx-w/2+0.01, y, cz, 0.02, h, d, occ=False); y += h
        g.solid(0, 0, 0.36, 0.28)
    stack("Books_chair", 9.95, 3.75, 4, 1); stack("Books_floor", 0.55, 2.55, 6, 2); stack("Books_floor2", 0.95, 2.40, 3, 3)
    # side table by the fire
    g = Group("SideTable", 8.55, 4.10); g.box("walnut", 0, 0.50, 0, 0.46, 0.05, 0.46); g.box("walnut", 0, 0.05, 0, 0.08, 0.45, 0.08, grain="y"); g.box("walnut", 0, 0, 0, 0.32, 0.05, 0.32)
    g.box("wax", -0.08, 0.55, -0.04, 0.12, 0.10, 0.12); g.box("wood_dark", 0.10, 0.55, 0.08, 0.20, 0.05, 0.16, top="pages", occ=False); g.solid(0, 0, 0.42, 0.42)
    # right wall
    g = Group("Pictures_right", 10.44, 4.2, 1); r = REG["frog"]; g.box("brass", 0.55, 1.95, 0, r[2]/PPU, r[3]/PPU, 0.06, front="frog"); r = REG["landscape"]; g.box("brass", -0.55, 2.0, 0, r[2]/PPU, r[3]/PPU, 0.06, front="landscape")
    g = Group("Sideboard", 10.16, 1.9, 1); g.box("walnut", 0, 0.06, 0, 1.5, 0.72, 0.48, cut=0.4); g.box("walnut", 0, 0.78, 0, 1.6, 0.06, 0.56)
    for sx in (-.38, .38): g.box("panelling", sx, 0.12, -0.25, 0.62, 0.58, 0.02, occ=False)
    g.box("brass", -0.5, 0.84, 0, 0.14, 0.04, 0.14); g.box("wax", -0.5, 0.88, 0, 0.07, 0.24, 0.07); g.box("glow", -0.5, 1.13, 0, 0.045, 0.09, 0.045, occ=False); g.box("navy", 0.2, 0.84, 0, 0.16, 0.26, 0.16); g.box("green", 0.45, 0.84, 0, 0.12, 0.34, 0.12)
    g.solid(0, 0, 1.5, 0.48)

# ---------------------------------------------------------------- bake
STUDY_WALLS = ((0, -0.5), (0, 10.5), (2, 7.5), (1, 0.0))
def bake(kit="study", walls=STUDY_WALLS, loose=(), look=None):
    """
    Ambient occlusion into vertex colour, by casting rays at the boxes.

    loose names pieces that move. They neither darken what they leave behind
    nor get darkened by it, or a door would open on a room still wearing the
    door's shadow.
    """
    every = np.array(OCC, float); own = np.array(OWNER)
    def occluders(g):
        keep = (own == g.name) if g.name.startswith(tuple(loose)) and loose else ~np.array([o.startswith(tuple(loose)) and bool(loose) for o in own])
        return every[keep][:, :3], every[keep][:, 3:]
    k = 72; i = np.arange(k)+0.5; phi = math.pi*(1+5**0.5)*i; ct = np.sqrt(1-i/k); st = np.sqrt(i/k)
    hemi = np.stack([np.cos(phi)*st, np.sin(phi)*st, ct], 1); cache = {}
    def ao(p, n, lo, hi, who, reach=1.5):
        key = (who, *(round(v, 3) for v in (*p, *n)))
        if key in cache: return cache[key]
        n = np.array(n, float); a = np.array([0, 1, 0]) if abs(n[1]) < 0.9 else np.array([1, 0, 0])
        t = np.cross(a, n); t /= np.linalg.norm(t); b = np.cross(n, t)
        D = hemi@np.stack([t, b, n]); D[np.abs(D) < 1e-6] = 1e-6; o = np.array(p)+n*0.012
        near = np.all((lo < o+reach) & (hi > o-reach), 1); L, H_ = lo[near], hi[near]; dist = np.full(k, reach)
        if len(L):
            t1 = (L[None]-o)/D[:, None]; t2 = (H_[None]-o)/D[:, None]
            tn = np.minimum(t1, t2).max(2); tf = np.maximum(t1, t2).min(2)
            ok = (tf > np.maximum(tn, 0)) & (tn > 0.004); dist = np.minimum(dist, np.where(ok, tn, reach).min(1))
        for ax, v in (walls if not who else ()):
            tt = (v-o[ax])/D[:, ax]; dist = np.minimum(dist, np.where(tt > 0.02, tt, reach))
        cache[key] = float(0.30+0.70*np.mean(dist/reach)**0.75); return cache[key]
    out = []; tris = 0
    for g in GROUPS:
        subs = []; lo, hi = occluders(g); who = g.name if loose and g.name.startswith(tuple(loose)) else ""
        for t, quads in g.quads.items():
            v, n, uv, c = [], [], [], []
            for P, N, U in quads:
                for p, u in zip(P, U):
                    v += [round(p[0]-g.x, 4), round(p[1], 4), round(p[2]-g.z, 4)]; n += N; uv += [round(u[0], 5), round(u[1], 5)]
                    c.append(round(1.0 if TEX[t]["emit"] >= 1 else ao(p, N, lo, hi, who), 3))
            tris += len(quads)*2; subs.append(dict(tex=t, v=v, n=[round(float(q), 3) for q in n], uv=uv, ao=c))
        out.append(dict(name=g.name, x=g.x, z=g.z, subs=subs, solids=[dict(zip(("x", "y", "z", "w", "h", "d"), map(lambda q: round(q, 4), s))) for s in g.solids]))
    (OUT/f"{kit}_kit.json").write_text(json.dumps(dict(textures=list(TEX.values()), groups=out, halos=HALOS, **(dict(look=look) if look else {})), separators=(",", ":")))
    print(f"{len(TEX)} textures, {len(out)} groups, {tris} triangles, {(OUT/f'{kit}_kit.json').stat().st_size//1024} KB")

if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    floorboards(); wood("walnut", WALNUT, 21, 0.34, 0.74); wood("oak", OAK, 23, 0.40, 0.80); wood("wood_dark", WALNUT, 25, 0.10, 0.34)
    panelling(); wallpaper(); brickwork(); stonework(); drapes(); rug()
    for nm, pal, sd in (("wine", WINE, 31), ("green", GREEN, 32), ("navy", NAVY, 33), ("gold", GOLD, 34)): cloth(nm, pal, sd)
    atlas(); view(); flames(); clues(); solids(); shell(); furnish(); bake()
