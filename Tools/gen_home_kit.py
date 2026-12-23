#!/usr/bin/env python3
"""
Home, twice, and the library.

    home_morning   the prologue. Daylight, a jigsaw all over the table, one
                   chair out and the other pushed in.
    home           the ending. Curtains closed, the fire up, the table cleared
                   and both chairs pulled out. It is the only room in the game
                   with no cold light in it at all.
    library        the last picture. Freddie and Brandon's own, from his
                   photograph: shelves to the ceiling, garland and two wreaths,
                   the red chair, the tree, a train going round under it.

    python3 Tools/gen_home_kit.py [name]
"""
import math, random, sys
from pathlib import Path
import numpy as np
import case_kit as C
from case_kit import K, Group, REG, PPU, ramp, paint, noise, tex, region, art, table, candle, shell, posts, shaft, pool, lamp, look, LEAF, TERRA, SNOW, leafy
K.OUT = Path(__file__).resolve().parent.parent / "Assets/_Project/Art/Rooms/Home"
SAGE = ramp("39463f", "4c5d54", "647a6e", "80968a", "a0b3a4", "c4d0bf")
MILK = ramp("7d7468", "a59a8a", "c8bda9", "e2d9c6", "f3ecdc", "fffaf0")
HONEY = ramp("4e2c18", "704324", "935d34", "b57b48", "d29c64", "e9bf8a")
PALEOAK = ramp("5e4a38", "7e6650", "9d846a", "bba186", "d4bea2", "ead9c0")
MUSTARD = ramp("5e3a10", "8a5a18", "b98022", "dda63a", "f2c96a", "ffe6a4")
INKBLUE = ramp("0d1328", "141d3a", "1d2a50", "2a3b68", "40538a", "6076ac")
SCARLET = ramp("4e0c14", "7c141c", "ac1f26", "d4342f", "ee5c4a", "ff9076")
KRAFT = ramp("6e4a2c", "92683f", "b58a58", "d2ac7c", "e8cba4")
AMBER, FLAME = (1, .74, .42), (1, .56, .24)

# ---------------------------------------------------------------- surfaces and small art
def wrap(name, base, mark, kind):
    a = np.zeros((32, 32, 3), np.uint8); a[:] = paint(.62+(noise(32, 32, 4, 4, 400+len(name))-.5)*.16, base, .4); yy, xx = np.mgrid[0:32, 0:32]
    m = ((xx+yy) % 8 < 3) if kind == "stripe" else ((xx % 8 == 3) & (yy % 8 == 3)) | ((np.abs(xx % 8-3)+np.abs(yy % 8-3)) == 1) if kind == "star" else ((xx % 10 < 2) | (yy % 10 < 2)); a[m] = mark[4]; tex(name, a)

def surfaces():
    K.floorboards("boards_home", HONEY); K.floorboards("boards_library", PALEOAK); C.plaster("sage", SAGE, 401, .46); C.plaster("inkblue", INKBLUE, 403, .44); C.plaster("milkwall", MILK, 405, .60)
    K.panelling("panel_milk", MILK); K.panelling("panel_ink", INKBLUE); K.brickwork("brick"); K.stonework(); K.drapes()
    K.wood("walnut", K.WALNUT, 21, .34, .74); K.wood("oak", K.OAK, 23, .40, .80); K.wood("wood_dark", K.WALNUT, 25, .10, .34); K.wood("white", MILK, 27, .50, .92)
    for n, p, s in (("wine", K.WINE, 31), ("green", K.GREEN, 32), ("navy", K.NAVY, 33), ("gold", K.GOLD, 34), ("cream", K.CREAM, 35), ("terra", TERRA, 37), ("scarlet", SCARLET, 42), ("fleece", MILK, 43), ("sagecloth", SAGE, 44)): K.cloth(n, p, s)
    yy, xx = np.mgrid[0:32, 0:32]; v = .46+.22*np.sin((xx+2*np.sin(yy/8*2*np.pi))/8*2*np.pi)+.12*((yy+xx//4) % 3 == 0); tex("knit", paint(np.clip(v, 0, 1), MUSTARD, .3), v*.6)          # the throw off the end of the bed
    v = .5+(noise(32, 32, 4, 4, 206)-.5)*.6; tex("leaves", paint(v, LEAF, .8), v, strength=1.4)
    v = .24+(noise(32, 32, 4, 2, 407)-.5)*.46+(noise(32, 32, 2, 2, 408)-.5)*.22; tex("needles", paint(np.clip(v, 0, 1), LEAF, .8), v, strength=1.4)
    K.solids(); K.flames(); tex("bulb", np.full((8, 8, 3), (255, 226, 168), np.uint8), emit=2.2); tex("coals", paint(np.clip(.30+(noise(16, 16, 2, 2, 381)-.4)*1.3, 0, 1), K.FIRE, .6), emit=1.7)
    for n, c in (("bauble_red", (214, 44, 48)), ("bauble_blue", (86, 128, 196)), ("bauble_silver", (222, 228, 238)), ("bauble_gold", (244, 190, 78))): tex(n, np.full((8, 8, 3), c, np.uint8), emit=.18)
    m = np.linspace(.9, .4, 48)[:, None]*np.ones((1, 32)); yy, xx = np.mgrid[0:48, 0:32]; m[(xx+yy) % 40 < 5] += .2; tex("mirror", paint(np.clip(m, 0, 1), ramp("5a5048", "7e7264", "a59884", "cbbfa6", "eee4cc"), .5), emit=.06)
    tex("paperwhite", paint(.82+(noise(16, 16, 4, 4, 384)-.5)*.2, K.CREAM, .3))
    wrap("wrap_red", SCARLET, K.CREAM, "star"); wrap("wrap_green", K.GREEN, K.GOLD, "stripe"); wrap("wrap_kraft", KRAFT, SCARLET, "plaid"); wrap("wrap_navy", K.NAVY, SNOW, "star"); wrap("wrap_gold", K.GOLD, K.CREAM, "stripe")
    H, W = 96, 160; yy, xx = np.mgrid[0:H, 0:W]; n = noise(H, W, 4, 4, 409); e = np.minimum.reduce([yy, xx, H-1-yy, W-1-xx]); a = paint(.56+(n-.5)*.24, MILK, .4)                          # a woven rug
    def put(mask, pal, val): a[mask] = paint(val+(n-.5)*.2, pal, .4)[mask]
    put((e >= 4) & (e < 14), SAGE, .5); put((e == 4) | (e == 13), TERRA, .55); band = (np.abs(((xx+4*np.abs((yy % 12)-6)) % 32)-16) < 5) & (e > 18); put(band, KRAFT, .60); put((np.abs(((xx+4*np.abs((yy % 12)-6)) % 32)-16) < 2) & (e > 18), TERRA, .62)
    put((e >= 14) & (e < 17), MUSTARD, .5); f = (xx < 3) | (xx > W-4); put(f, MILK, .7); a[f & (yy % 3 == 0)] = TERRA[0]; tex("rug_home", a, n*.5, strength=.7)
    H, W = 112, 352; yy, xx = np.mgrid[0:H, 0:W]; C.windows(); K.TEX.pop("view", None); (K.OUT/"view.png").unlink(missing_ok=True); [q.unlink() for q in K.OUT.glob("view*")]

def small_art():
    K.atlas(); K.TEX.pop("atlas", None); q = random.Random(51)
    def wreath(name, n, bow):
        a, m = leafy(n, n+(8 if bow else 0)); yy, xx = np.mgrid[0:a.shape[0], 0:n]; c = (n-1)/2; d = np.hypot(xx-c, yy-c); g = noise(a.shape[0]+2, n+2, 2, 2, 411)[:a.shape[0], :n]; r = (d < c+.4-(g > .62)*1.6) & (d > c*.50+(g > .6))
        a[r] = paint(np.clip(.66-(xx+yy-n)/n*.4+(g-.5)*.9, 0, 1), LEAF, .8)[r]; m |= r
        for k in range(9): t = k*.7+.3; x, y = int(c+c*.76*math.cos(t)), int(c+c*.76*math.sin(t)); a[y, x] = SCARLET[4]; a[min(y+1, a.shape[0]-1), x] = SCARLET[2]; m[y, x] = True
        if bow:
            b = int(c)
            for (x0, x1, y0, y1) in ((-6, -1, -3, 3), (2, 7, -3, 3)):
                a[n-5+y0:n-5+y1, b+x0:b+x1] = SCARLET[3]; m[n-5+y0:n-5+y1, b+x0:b+x1] = True; a[n-5+y0, b+x0:b+x1] = SCARLET[4]; a[n-5+y1-1, b+x0:b+x1] = SCARLET[1]
            for k in range(10):
                for s in (-1, 1): x = b+s*(1+k//3); y = n-3+k; a[y, x-1 if s < 0 else x:x+1 if s < 0 else x+2] = SCARLET[3 if s < 0 else 2]; m[y, x-1 if s < 0 else x:x+1 if s < 0 else x+2] = True
            a[n-7:n-3, b-1:b+2] = SCARLET[4]; m[n-7:n-3, b-1:b+2] = True
        region(name, a, m)
    wreath("wreath", 26, False); wreath("wreath_bow", 26, True); wreath("berries", 20, False)
    for i, (body, cuff) in enumerate(((SCARLET, MILK), (K.GREEN, MILK), (MILK, SCARLET), (MUSTARD, MILK))):
        a, m = leafy(13, 18)
        for y in range(18):
            x0, x1 = (3, 9) if y < 12 else (3, 11) if y < 16 else (4, 10)
            a[y, x0:x1] = paint(np.linspace(.8, .4, x1-x0)[None], cuff if y < 4 else body, .3)[0]; m[y, x0:x1] = True
        a[11:13, 3:6] = cuff[3]; a[14:17, 9:11][m[14:17, 9:11]] = cuff[3]; region(f"stocking{i}", a, m)
    a, m = leafy(22, 34)                                                                                       # a cuckoo clock
    for y in range(9): a[y, 11-y-1:11+y+1] = K.WALNUT[5 if y % 3 else 3]; m[y, 11-y-1:11+y+1] = True
    a[8:24, 3:19] = K.WALNUT[4]; m[8:24, 3:19] = True; a[8:24, 3] = K.WALNUT[6]; a[23, 3:19] = K.WALNUT[1]; yy, xx = np.mgrid[0:34, 0:22]; d = np.hypot(xx-10.5, yy-16.5); a[d < 5.6] = K.GOLD[2]; a[d < 4.7] = K.CREAM[4]; a[13:17, 10] = a[16, 10:14] = K.IRON[0]
    a[4:8, 9:13] = K.IRON[0]; a[5:7, 10:12] = K.GOLD[4]
    for x in (7, 14): a[24:32, x] = K.GOLD[2]; m[24:32, x] = True; a[29:33, x-1:x+2] = K.WALNUT[5]; m[29:33, x-1:x+2] = True
    region("cuckoo", a, m)
    cols = [K.MOON[3], K.MOON[4], K.GREEN[4], K.WINE[4], K.GOLD[3], K.CREAM[3], TERRA[3]]                       # most of a jigsaw, and the rest of it
    a, m = leafy(52, 30)
    for r in range(5):
        for k in range(8):
            if (r, k) in ((0, 7), (1, 6), (1, 7), (2, 7), (4, 6), (4, 7), (3, 7), (0, 6)): continue
            b = cols[(r*3+k*2+r*k) % 7]; y, x = 3+r*5, 2+k*5; a[y:y+5, x:x+5] = b; a[y+4, x:x+5] = (b*.72).astype(np.uint8); a[y:y+5, x+4] = (b*.8).astype(np.uint8); m[y:y+5, x:x+5] = True
            if (r+k) % 2: a[y+2, x+4] = cols[(r*3+(k+1)*2+r*(k+1)) % 7]
    for (x, y) in ((42, 4), (46, 9), (40, 13), (47, 16), (43, 21), (37, 24), (48, 25), (45, 1)): b = cols[(x+y) % 7]; a[y:y+4, x:x+4] = b; a[y+3, x:x+4] = (b*.7).astype(np.uint8); m[y:y+4, x:x+4] = True
    region("spread", a, m)
    a = np.zeros((20, 26, 3), np.uint8); a[:] = K.MOON[3]; a[12:] = K.GREEN[3]; a[6:14, 8:18] = K.WINE[4]; a[4:7, 7:19] = K.WALNUT[3]; a[9:12, 11:14] = K.GOLD[4]; a[0] = a[:, 0] = K.CREAM[5]; a[-1] = a[:, -1] = K.CREAM[1]; a[15:18, 3:23] = K.CREAM[4]; a[16, 5:21:2] = K.WINE[3]; region("boxlid", a)
    for i, (c, e) in enumerate(((ramp("4a2e1c", "6e4628", "96653c", "bd8a58", "dcb486"), K.CREAM), (ramp("8a7a62", "ab9a7e", "cbbb9c", "e4d7bb", "f6eed8"), SCARLET))):                      # two stuffed bears
        a, m = leafy(14, 16); yy, xx = np.mgrid[0:16, 0:14]
        for (cx, cy, r) in ((3.4, 2.6, 2), (9.6, 2.6, 2), (6.5, 11.5, 4.3), (6.5, 5.2, 4), (3, 14, 1.9), (10, 14, 1.9), (2.4, 10, 1.7), (10.6, 10, 1.7)): d = np.hypot(xx-cx, yy-cy); g = d < r; a[g] = paint(np.clip(.72-((xx-cx)+(yy-cy))/r*.22, 0, 1), c, .3)[g]; m |= g
        a[4, 5] = a[4, 8] = K.IRON[0]; a[6, 6:8] = K.IRON[1]; a[8:10, 4:10] = e[3]; region(f"bear{i}", a, m)
    a, m = leafy(18, 18); yy, xx = np.mgrid[0:18, 0:18]; t = np.arctan2(yy-8.5, xx-8.5); r = np.hypot(xx-8.5, yy-8.5); g = r < 4.2+4.2*np.abs(((t+math.pi/2)/(2*math.pi/5)) % 1-.5)*2; a[g] = K.GOLD[4]; a[g & (xx > 9)] = K.GOLD[3]; m |= g; region("star", a, m)
    a, m = leafy(30, 34)                                                                                       # hydrangeas in a pot
    yy, xx = np.mgrid[0:34, 0:30]; n = noise(34, 30, 2, 2, 413)
    for (cx, cy) in ((8, 9), (17, 6), (23, 11), (14, 13)): d = np.hypot(xx-cx, yy-cy); g = d < 6.2; a[g] = paint(np.clip(.8-((xx-cx)+(yy-cy))/6*.2+(n-.5)*.5, 0, 1), MILK, .6)[g]; m |= g
    for k in range(8): x = 4+k*3; g = (np.abs(xx-x) < 2) & (yy > 14) & (yy < 21) & ~m; a[g] = LEAF[2+k % 3]; m |= g
    C.pot(a, m, 15, 20, 14, 13, TERRA); region("hydrangea", a, m)
    tex("atlas", K.ATLAS, cutout=K.ATLAS_A)

# ---------------------------------------------------------------- furniture
def flat(g, reg, cx, y, cz, sc=1.0):
    r = REG[reg]; A = K.AS; w, d = r[2]/PPU*sc, r[3]/PPU*sc; g.quad("atlas", [(cx-w/2, y, cz-d/2), (cx+w/2, y, cz-d/2), (cx+w/2, y, cz+d/2), (cx-w/2, y, cz+d/2)], (0, 1, 0), [(r[0]/A, 1-(r[1]+r[3])/A), ((r[0]+r[2])/A, 1-(r[1]+r[3])/A), ((r[0]+r[2])/A, 1-r[1]/A), (r[0]/A, 1-r[1]/A)])

def chair(name, x, z, turn, cushion):
    """Its back is on +z before turning."""
    g = Group(name, x, z, turn); g.box("oak", 0, .42, 0, .46, .06, .44); g.box(cushion, 0, .48, -.01, .40, .06, .38)
    for sx in (-1, 1):
        g.box("oak", sx*.19, 0, -.17, .055, .42, .055, grain="y"); g.box("oak", sx*.19, 0, .19, .055, 1.04, .055, grain="y")
    g.box("oak", 0, .92, .19, .44, .12, .05); [g.box("oak", dx, .50, .19, .045, .42, .035, grain="y") for dx in (-.09, .09)]; g.solid(0, .01, .42, .42)

def armchair(name, x, z, turn, t, throw=None):
    g = Group(name, x, z, turn); g.box(t, 0, .14, 0, .74, .26, .68); g.box(t, 0, .40, -.04, .52, .12, .56); g.box(t, 0, .40, .30, .78, .70, .16)
    for sx in (-.37, .37): g.box(t, sx, .30, 0, .15, .38, .68)
    for sx in (-.31, .31): [g.box("wood_dark", sx, 0, sz, .07, .14, .07) for sz in (-.28, .28)]
    if throw: g.box(throw, .14, .62, .205, .38, .50, .03); g.box(throw, .14, 1.10, .30, .38, .03, .20); g.box(throw, .16, .52, -.06, .36, .035, .56); g.box(throw, .17, .20, -.355, .34, .33, .03)
    g.solid(0, 0, .74, .68)

def mug(g, x, y, z, t): g.box(t, x, y, z, .10, .11, .10); g.box("wood_dark", x, y+.108, z, .07, .004, .07, occ=False); g.box(t, x+.07, y+.03, z, .04, .06, .03, occ=False)

def garland(g, x0, x1, y, z, drop=.10, swags=2, lights=5.5, thick=.13):
    n = int((x1-x0)/.105)
    for k in range(n+1):
        t = k/n; s = drop*math.sin(math.pi*((t*swags) % 1.0)) if 0 < t < 1 else 0; h = thick*(1+.25*math.sin(k*2.3)); g.box("leaves", x0+(x1-x0)*t, y-s-h/2, z+.02*math.sin(k*1.7), .15, h, .13, occ=False)
    for k in range(int((x1-x0)*lights)):
        t = (k+.5)/int((x1-x0)*lights); s = drop*math.sin(math.pi*((t*swags) % 1.0)); g.box("bulb" if k % 3 else "bauble_red", x0+(x1-x0)*t, y-s-.03+.05*math.sin(k*2.1), z-.085, .045, .045, .04, occ=False)

def tier(g, y, r, h, t):
    """One skirt of a fir tree, open underneath."""
    for ax in range(8):
        a0, a1 = 2*math.pi*(ax-.5)/8, 2*math.pi*(ax+.5)/8; k = .16; P = [(r*math.sin(a0), y, -r*math.cos(a0)), (r*math.sin(a1), y, -r*math.cos(a1)), (r*k*math.sin(a1), y+h, -r*k*math.cos(a1)), (r*k*math.sin(a0), y+h, -r*k*math.cos(a0))]
        am = 2*math.pi*ax/8; l = math.hypot(h, r); g.quad(t, P, (math.sin(am)*h/l, r/l, -math.cos(am)*h/l), [(0, 0), (r*.8, 0), (r*.5, 1), (r*.3, 1)], .3)

def tree(name, x, z, s=1.0, tiers=6):
    q = random.Random(77); g = Group(name, x, z); g.box("wood_dark", 0, 0, 0, .16, .4, .16, grain="y"); g.box("wine", 0, .02, 0, .9, .05, .9, occ=False); top = .22
    for k in range(tiers):
        r = (1.10-k*.165)*s; y = top+k*.52*s; tier(g, y, r, .86*s, "needles")
        for j in range(int(9-k)):                                                                      # tufts break the edge up, and carry the baubles
            a = 2*math.pi*(j+.5*(k % 2))/int(9-k)+q.uniform(-.1, .1); g.box("needles", r*.93*math.sin(a), y-.03, -r*.93*math.cos(a), .20*s, .13*s, .20*s, occ=False)
        for j in range(int(24-3*k)):
            a = q.uniform(-1.9, 1.9); v = q.uniform(.08, .8); rr = r*(1-v*.84)+.035; b = q.random(); px, pz = rr*math.sin(a), -rr*math.cos(a); py = y+v*.86*s
            if b < .58: g.box("bulb", px, py, pz, .045, .045, .045, occ=False)
            else: g.box(("bauble_red", "bauble_silver", "bauble_blue", "bauble_gold")[int(b*97) % 4], px, py-.05, pz, .10, .10, .10, occ=False)
    y = top+tiers*.52*s+.26*s; art(g, "star", 0, y, -.05, .75); K.HALOS.append(dict(g="", x=x, y=y+.2, z=z-.12, r=.7)); K.OCC.append((x-.8*s, 0, z-.8*s, x+.8*s, 1.6, z+.8*s)); K.OWNER.append(name); g.solid(0, 0, 1.5*s, 1.5*s); return g

def gift(g, x, y, z, w, h, d, t, ribbon="scarlet"):
    g.box(t, x, y, z, w, h, d); g.box(ribbon, x, y, z, w+.012, h+.008, .055, occ=False); g.box(ribbon, x, y, z, .055, h+.008, d+.012, occ=False); [g.box(ribbon, x+s*.055, y+h, z, .09, .055, .05, occ=False) for s in (-1, 1)]

# ---------------------------------------------------------------- Home
def home(evening):
    q = random.Random(9); strips = []; shell("boards_home", "sage", "panel_milk", "white", 1.18, "white")
    g = Group("rug_kit", 4.35, 4.15); w, d = 160/PPU*.86, 96/PPU*1.12; g.quad("rug_home", [(-w/2, .012, -d/2), (w/2, .012, -d/2), (w/2, .012, d/2), (-w/2, .012, d/2)], (0, 1, 0), [(0, 0), (1, 0), (1, 1), (0, 1)], .25)
    g = Group("hearthrug_kit", 8.62, 4.72); g.quad("fleece", [(-1.05, .014, -.85), (1.05, .014, -.85), (1.05, .014, .85), (-1.05, .014, .85)], (0, 1, 0), [(0, 0), (2, 0), (2, 1.7), (0, 1.7)], .25)
    # the fireplace: four stockings, two of them small
    g = Group("Fireplace", 9.0, 7.12); bw = 2.6; D = .62
    for sx in (-1, 1): g.box("brick", sx*.93, 0, 0, .74, 1.24, D, cut=.3); g.box("white", sx*.60, 0, -.05, .12, 1.10, D)
    g.box("brick", 0, 1.24, .04, bw-.3, K.WH-1.24, D-.08, cut=.35); g.box("wood_dark", 0, 0, .29, 1.2, 1.12, .02, occ=False); g.box("white", 0, 1.02, -.05, 1.32, .16, D)
    g.box("white", 0, 1.24, -.12, 2.86, .11, D+.24, cut=.4); g.box("white", 0, 1.17, -.09, 2.70, .07, D+.12); g.box("stone", 0, 0, -.52, 2.60, .07, .62, cut=.3)
    for k, (lx, ly, lz) in enumerate(((-.02, .10, -.05), (.05, .10, .10), (0, .21, .02))): g.box("wood_dark", lx, ly, lz, .74-.1*k, .12, .13, occ=False)
    g.box("coals", 0, .06, .02, .80, .06, .34, occ=False)
    for sx in (-.42, .42): g.box("iron", sx, 0, -.16, .05, .34, .05); g.box("brass", sx, .34, -.16, .08, .08, .08)
    for k, (x, sc) in enumerate(((-1.14, 1.0), (-.80, 1.0), (.80, .74), (1.14, .74))): art(g, f"stocking{k}", x, 1.20-18/PPU*sc, -.475, sc)
    garland(g, -1.36, 1.36, 1.38, -.36, .09, 3, 6.5); candle(g, -1.16, 1.35, -.08, .28, "brass"); candle(g, -.98, 1.35, -.02, .18, "brass"); candle(g, 1.12, 1.35, -.06, .24, "brass")
    # the arched mirror
    for sx in (-1, 1): g.box("gold", sx*.56, 1.62, -.28, .08, 1.30, .07)
    g.box("gold", 0, 1.58, -.28, 1.20, .08, .07); g.quad("mirror", [(-.53, 1.66, -.27), (.53, 1.66, -.27), (.53, 2.94, -.27), (-.53, 2.94, -.27)], (0, 0, -1), [(0, 0), (1, 0), (1, 1), (0, 1)])
    for j in range(10):
        t0, t1 = math.pi*j/10, math.pi*(j+1)/10; p = [(-.56*math.cos(t), 2.90+.42*math.sin(t)) for t in (t0, t1)]; o = [(-.64*math.cos(t), 2.90+.50*math.sin(t)) for t in (t0, t1)]
        g.quad("gold", [(p[0][0], p[0][1], -.30), (p[1][0], p[1][1], -.30), (o[1][0], o[1][1], -.30), (o[0][0], o[0][1], -.30)], (0, 0, -1), [(0, 0), (.2, 0), (.2, .1), (0, .1)]); g.quad("mirror", [(p[0][0], 2.90, -.268), (p[1][0], 2.90, -.268), (p[1][0], p[1][1], -.268), (p[0][0], p[0][1], -.268)], (0, 0, -1), [(.5+p[0][0]*.9, .9), (.5+p[1][0]*.9, .9), (.5+p[1][0]*.9, 1), (.5+p[0][0]*.9, 1)])
    g.solid(0, 0, 2.6, .66); g.solid(0, -.45, 2.6, .42); strips.append(dict(tex="flames", x=9.0, y=.46 if evening else .40, z=7.02, w=.92, h=.76 if evening else .56, frames=8, fps=9)); K.HALOS.append(dict(g="", x=9.0, y=.55, z=6.7, r=1.6 if evening else 1.1))
    g = Group("Logs", 7.38, 6.98); g.box("wood_dark", 0, 0, 0, .44, .26, .38); [g.box("oak", -.13+k*.09, .22+(k % 2)*.05, 0, .08, .10, .46) for k in range(4)]; g.solid(0, 0, .44, .38)
    # the window
    g = Group("Window", 1.75, 0); W, H, y0 = 1.60, 1.95, 1.05
    if evening:
        for sx in (-1, 1): g.box("drapes", sx*.52, .16, 7.26, 1.06, 3.14, .18, grain="y", occ=False); g.box("gold", sx*.52, .28, 7.16, 1.06, .06, .02, occ=False)
    else:
        g.quad("morning", [(-W/2, y0, 7.45), (W/2, y0, 7.45), (W/2, y0+H, 7.45), (-W/2, y0+H, 7.45)], (0, 0, -1), [(.60, .02), (.86, .02), (.86, 1), (.60, 1)])
        for sx in (-1, 1): g.box("white", sx*W/2, y0-.05, 7.38, .11, H+.1, .16, grain="y"); g.box("drapes", sx*1.02, .16, 7.24, .34, 3.14, .18, grain="y", occ=False)
        g.box("white", 0, y0+H, 7.38, W+.2, .11, .18); g.box("white", 0, y0-.10, 7.32, W+.3, .09, .32); g.box("white", 0, y0, 7.41, .05, H, .05, grain="y", occ=False); g.box("white", 0, y0+H*.62, 7.41, W, .05, .05, occ=False)
    g.box("brass", 0, 3.32, 7.24, 2.55, .06, .06, occ=False)
    K.bookcase("Bookcase", 4.35, 7.22, 2.2, 2.55, shelves=4); g = Group("OnTop", 4.35, 7.16); art(g, "bear0", -.72, 2.61, 0, .9); art(g, "fern", .62, 2.60, 0, .8); g.box("wrap_kraft", -.10, 2.60, .02, .50, .20, .28); g.box("navy", -.06, 2.80, .02, .36, .12, .24)
    g = Group("Wall", 0, 7.42); art(g, "cuckoo", 6.32, 1.92, 0, 1.15); art(g, "frog", 7.08, 1.92, .0, 1.0, "walnut")
    # the table
    g = table("Table", 4.0, 4.42, 1.86, .98, .80, "oak")
    if evening:
        candle(g, .10, .80, .16, .24, "brass"); mug(g, -.44, .80, -.16, "sagecloth"); mug(g, .46, .80, -.22, "terra"); g.box("cream", -.62, .80, .20, .30, .025, .30); [g.box("oak", -.62+dx, .825, .20+dz, .09, .04, .09, occ=False) for dx, dz in ((-.06, 0), (.06, .05), (0, -.07))]
        g.box("navy", .60, .80, .22, .42, .13, .30); g.box("paperwhite", .60, .93, .22, .40, .01, .28, occ=False); g.box("gold", .14, .805, -.26, .20, .018, .02, occ=False); g.box("paperwhite", .02, .802, -.14, .24, .008, .30, occ=False)
    else:
        flat(g, "spread", -.02, .806, .02, 1.0); mug(g, .78, .80, .30, "sagecloth"); g.box("cream", -.80, .80, .34, .20, .025, .20)
    if evening: chair("Chair_his", 4.0, 5.55, 0, "terra"); chair("Chair_yours", 4.0, 3.18, 2, "sagecloth")
    else: chair("Chair_his", 4.0, 5.55, 0, "terra"); chair("Chair_yours", 4.0, 3.72, 2, "sagecloth")
    if not evening:                                                                                # it came in a box, and the box is already on the floor
        g = Group("JigsawBox", 2.55, 3.35); g.box("navy", 0, 0, 0, .74, .12, .54); g.box("cream", 0, .115, 0, .66, .01, .46, occ=False); [g.box(("navy", "green", "wine", "gold")[k % 4], q.uniform(-.28, .28), .12, q.uniform(-.18, .18), .05, .012, .05, occ=False) for k in range(12)]; art(g, "boxlid", -.30, .02, .34, 1.0, "navy"); g.solid(0, .04, .70, .56)
    g = Group("Pendant", 4.0, 4.42); g.box("iron", 0, 3.02, 0, .03, 1.0, .03, occ=False); g.box("sagecloth", 0, 2.80, 0, .50, .16, .50, occ=False); g.box("sagecloth", 0, 2.96, 0, .28, .10, .28, occ=False); g.box("bulb", 0, 2.785, 0, .40, .02, .40, occ=False)
    # his chair, and the mustard throw
    armchair("Armchair", .95, 5.35, 3, "sagecloth", "knit")
    g = Group("Lamp", .55, 6.45); g.box("oak", 0, .52, 0, .56, .05, .50); [g.box("oak", sx*.22, 0, sz*.19, .05, .52, .05, grain="y") for sx in (-1, 1) for sz in (-1, 1)]; g.box("terra", 0, .57, .04, .16, .24, .16); g.box("milkwall", 0, .84, .04, .40, .28, .40); g.box("glow", 0, .82, .04, .30, .03, .30, occ=False); [g.box(c, .16, .57+k*.045, -.13, .22, .045, .16, occ=False) for k, c in enumerate(("wine", "navy"))]; g.solid(0, 0, .54, .48)
    g = Group("Sideboard", 10.12, 2.05, 1); g.box("walnut", 0, .08, 0, 1.70, .72, .46); g.box("walnut", 0, .80, 0, 1.80, .06, .52); [g.box("wood_dark", x, .16, -.235, .50, .56, .015, occ=False) for x in (-.56, 0, .56)]; [g.box("brass", x, .42, -.25, .05, .05, .03, occ=False) for x in (-.40, .16, .40)]
    art(g, "hydrangea", -.52, .86, 0, .92); art(g, "landscape", .16, .87, .10, .80, "gold"); mug(g, .66, .86, -.06, "cream"); g.box("scarlet", .56, .86, .10, .26, .04, .18, occ=False); g.solid(0, 0, 1.74, .50)
    g = Group("DogBed", 9.72, 4.85); g.box("terra", 0, 0, 0, .78, .10, .78, occ=False); g.box("cream", 0, .08, 0, .54, .05, .54, occ=False); [g.box("terra", dx, .06, dz, w_, .13, d_) for dx, dz, w_, d_ in ((0, .33, .78, .13), (-.33, 0, .13, .72), (.33, 0, .13, .72))]; g.solid(0, .1, .74, .60)
    g = Group("Bowls", 7.45, 6.05); [(g.box(t, dx, 0, 0, .28, .10, .26), g.box("wood_dark" if t == "terra" else "bauble_blue", dx, .09, 0, .18, .02, .16, occ=False)) for dx, t in ((-.19, "terra"), (.19, "sagecloth"))]; g.solid(0, 0, .62, .24)
    g = Group("Hall", .38, 1.35); g.box("oak", 0, 0, 0, .12, 1.72, .12, grain="y"); g.box("oak", 0, 0, 0, .46, .05, .46); [g.box("brass", sx*.12, 1.52, 0, .16, .04, .04, occ=False) for sx in (-1, 1)]; g.box("scarlet", -.15, .82, -.04, .11, .72, .08, occ=False); g.box("knit", .15, .98, -.05, .16, .56, .10, occ=False); g.solid(0, 0, .42, .42)
    g = Group("Boots", 1.0, .72); [g.box("walnut", x, 0, 0, .13, .32, .14) for x in (-.10, .08)]; [g.box("walnut", x, 0, -.09, .13, .11, .28) for x in (-.10, .08)]; g.solid(0, -.04, .34, .30)
    g = Group("Ball", 7.55, 3.15); g.box("scarlet", 0, 0, 0, .15, .15, .15); g.solid(0, 0, .12, .12)
    g = Group("mat_kit", 5, -.15); g.box("terra", 0, 0, 0, 1.3, .03, .62, occ=False); g.box("sagecloth", 0, .012, 0, 1.12, .022, .46, occ=False)
    lamps = [lamp("Hearth", 9.0, .80, 6.05, FLAME, 4.4, 8.5, True, "Fire"), lamp("Table", 4.0, 2.65, 4.42, (1, .84, .58), 3.4, 5.4, True, "Candle"), lamp("Reading", 1.0, 1.55, 5.55, AMBER, 1.8, 3.8, mood="Candle"), lamp("Mantel", 8.6, 2.6, 5.4, AMBER, 1.2, 3.6, mood="Candle"),
             lamp("Books", 4.6, 2.9, 5.9, (1, .80, .54), 1.5, 3.6), lamp("Door", 5, 2.4, .4, (1, .82, .58), 2.4, 5.5), lamp("Sideboard", 8.5, 2.2, 1.6, AMBER, 2.6, 4.5), lamp("Front", 2.0, 2.8, .2, (1, .82, .62), 2.6, 6)]
    if evening:
        return look([.30, .24, .23], [.26, .20, .18], [.19, .14, .12], [.10, .07, .06], 13, 30, [1, .76, .54], .42, [52, -26, 0], lamps, .7, saturation=6, bloom=1.35, vignette=.32, shadow_tint=(.52, .47, .52), light_tint=(.55, .50, .43), strips=strips, sparks=[(9.0, .3, 6.95)])
    day = [lamp("Window", 2.0, 2.3, 6.2, (1, .94, .82), 4.6, 7.5, True, "Daylight"), dict(lamps[0], power=3.2), dict(lamps[1], power=1.0, shadows=False), dict(lamps[2], power=.8), dict(lamps[4], power=1.0), dict(lamps[5], power=1.9, r=1, g=.92, b=.80), dict(lamps[6], power=2.0), dict(lamps[7], power=2.6, r=1, g=.93, b=.82)]
    return look([.40, .41, .47], [.33, .32, .34], [.24, .21, .19], [.16, .14, .14], 14, 34, [1, .88, .68], 1.95, [48, 142, 0], day, .8, exposure=.28, saturation=4, bloom=1.0, threshold=.95, vignette=.24, shadow_tint=(.47, .49, .55), light_tint=(.55, .51, .45), strips=strips,
        shafts=[shaft(1.05, 1.72, 2.95, 2.6, 3.7, 3.4, .40, (1, .90, .68)), shaft(1.80, 2.48, 2.95, 3.9, 5.0, 3.4, .40, (1, .90, .68))], pools=[pool([2.6, .03, 2.7, 5.0, .03, 2.7, 3.6, .03, 5.2, 1.4, .03, 5.2], .16, 2, 2, (1, .86, .62))], sparks=[(9.0, .3, 6.95)])

# ---------------------------------------------------------------- the library
def library():
    q = random.Random(4); shell("boards_library", "inkblue", "panel_ink", "walnut", 1.0, "walnut")
    for k in range(4): K.bookcase(f"Shelves_{k}", 1.75+k*2.16, 7.20, 2.14, 3.55, shelves=6)
    K.bookcase("Shelves_left", -.20, 5.55, 2.5, 3.55, 3, shelves=6); K.bookcase("Shelves_right", 10.20, 5.6, 2.4, 3.55, 1, shelves=6)
    g = Group("garland_kit", 0, 6.96); garland(g, .5, 9.7, 3.60, 0, .20, 4, 4.6, .20); g = Group("garland_side_kit", .06, 5.55, 3); garland(g, -1.3, 1.3, 3.60, -.02, .16, 1, 4.6, .20)
    g = Group("Wreaths", 0, 6.86); [(art(g, "wreath_bow", x, 1.92, 0, 1.18), g.box("scarlet", x, 2.96, .02, .07, .60, .02, occ=False)) for x in (3.90, 6.06)]
    g = Group("Bears", .10, 5.55, 3); [art(g, f"bear{k % 2}", x, y, -.10, .85) for k, (x, y) in enumerate(((-.8, 1.32), (-.35, 1.32), (.6, 1.87), (-.6, 2.42), (.35, .77), (.70, .77)))]
    # the red chair, with a berry wreath sat in it
    g = Group("RedChair", 2.20, 4.05, 0)
    for sx in (-1, 1): [g.box("oak", sx*.24, 0, sz*.22, .05, .44, .05, grain="y") for sz in (-1, 1)]
    g.box("oak", 0, .20, 0, .50, .03, .03, occ=False); g.box("scarlet", 0, .42, 0, .74, .09, .70); g.box("scarlet", 0, .48, .32, .78, .56, .10); g.box("scarlet", 0, 1.02, .34, .58, .10, .09)
    for sx in (-1, 1): g.box("scarlet", sx*.38, .46, .06, .09, .26, .56); g.box("scarlet", sx*.44, .70, .02, .14, .05, .46)
    art(g, "berries", 0, .51, .16, 1.0); g.box("cream", .12, .51, -.10, .16, .16, .14); g.box("leaves", .12, .66, -.10, .20, .12, .16, occ=False)
    g = Group("WallLamp", .02, 3.05); g.box("brass", 0, 1.95, 0, .05, .30, .05); g.box("brass", .22, 2.22, 0, .44, .04, .04, occ=False); g.box("brass", .46, 2.02, 0, .24, .18, .24, occ=False); g.box("glow", .46, 1.99, 0, .16, .04, .16, occ=False)
    g = Group("Plant", .55, 2.05); art(g, "fern", 0, 0, 0, 1.25)
    tree("Tree", 8.05, 5.05, 1.05, 6)
    g = Group("Gifts", 8.35, 3.95)
    for (x, z, w, h, d, t, r) in ((-1.35, .10, .46, .34, .40, "wrap_red", "cream"), (-.86, -.28, .40, .22, .36, "wrap_green", "gold"), (-1.28, .02, .30, .20, .28, "wrap_gold", "scarlet"), (.60, -.34, .54, .30, .42, "wrap_navy", "cream"), (1.10, -.02, .38, .44, .36, "wrap_kraft", "scarlet"), (.62, -.30, .32, .20, .28, "wrap_red", "gold"), (-.30, -.52, .34, .16, .28, "wrap_kraft", "green")):
        gift(g, x, .34 if (t, w) == ("wrap_gold", .30) else .30 if w == .32 else 0, z, w, h, d, t, r)
    g = Group("track_kit", 7.95, 3.60)                                                                 # the train that lives under the tree
    for k in range(34): a = math.pi*(1.02+.96*k/33); g.box("wood_dark", 1.75*math.cos(a), .002, .95+1.62*math.sin(a), .07, .02, .20 if abs(math.cos(a)) < .7 else .10, occ=False)
    g = Group("Train", 7.95, 3.60)
    for k, (t, h) in enumerate((("scarlet", .22), ("green", .15), ("gold", .15), ("navy", .15))):
        a = math.pi*(1.36+.075*k); x, z = 1.75*math.cos(a), .95+1.62*math.sin(a); g.box(t, x, .06, z, .24, h, .17); g.box("iron", x, .02, z, .22, .06, .19, occ=False)
        if k == 0: g.box("iron", x-.06, .28, z, .06, .12, .06, occ=False); g.box("scarlet", x+.06, .28, z, .10, .10, .16, occ=False); g.box("bulb", x-.13, .14, z, .02, .05, .05, occ=False)
    g = Group("rug_kit", 5.0, 2.95); w, d = 160/PPU*.92, 96/PPU*.92; g.quad("rug_home", [(-w/2, .012, -d/2), (w/2, .012, -d/2), (w/2, .012, d/2), (-w/2, .012, d/2)], (0, 1, 0), [(0, 0), (1, 0), (1, 1), (0, 1)], .25)
    return look([.32, .28, .36], [.27, .23, .26], [.21, .16, .14], [.05, .05, .09], 18, 44, [1, .82, .62], .70, [52, -22, 0], [
        lamp("Ceiling", 4.6, 3.4, 2.4, (1, .82, .56), 5.4, 8, True), lamp("Tree", 7.2, 1.7, 3.1, (1, .84, .54), 2.4, 4.6, mood="Candle"), lamp("Tree_top", 7.6, 3.2, 3.7, (1, .86, .60), 1.0, 3.4, mood="Candle"), lamp("Brass", .75, 1.9, 3.1, AMBER, 2.8, 4),
        lamp("Shelves_L", 2.6, 3.1, 5.9, (1, .78, .50), 2.8, 4.4), lamp("Shelves_R", 7.0, 3.1, 5.9, (1, .78, .50), 2.8, 4.4), lamp("Front", 5.0, 1.7, .4, (1, .86, .68), 4.4, 6)], .7, exposure=.50, saturation=8, bloom=2.0, threshold=.75, vignette=.26, shadow_tint=(.48, .48, .56), light_tint=(.55, .50, .43))

ROOMS = dict(home=lambda: home(True), home_morning=lambda: home(False), library=library)
def everything(): K.OUT.mkdir(parents=True, exist_ok=True); K.TEX.clear(); K.new_atlas(512); surfaces(); small_art()
if __name__ == "__main__":
    everything()
    for name in sys.argv[1:] or list(ROOMS): C.begin(); K.R.seed(7); L = ROOMS[name](); K.bake(name, ((0, -.5), (0, 10.5), (2, 7.5), (1, 0.0)), look=L)
