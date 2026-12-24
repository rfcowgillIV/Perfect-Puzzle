#!/usr/bin/env python3
"""
The whole house, as a dollhouse: every case is a room in it.

    upstairs      backstage (4)   lecture room (6)   workshop (5)
    downstairs    stone hall (2)  home               study (1)
    glass wing    greenhouse (3)

Home is behind the front doors. You walk past it at the start and it is the
last place you get to.

The front is two halves that meet between the double doors, so it opens the
way a dollhouse does. Those halves are door_left and door_right, and each has
its pivot on its own hinge.

    python3 Tools/gen_mansion_kit.py
"""
import math, random
from pathlib import Path
import numpy as np
import gen_study_kit as K
from gen_study_kit import Group, paint, noise, ramp, tex, region, PPU

K.OUT = Path(__file__).resolve().parent.parent / "Assets/_Project/Art/Rooms/Mansion"
K.OUT.mkdir(parents=True, exist_ok=True)
R = random.Random(12)
SLATE = ramp("171a26", "222739", "2f364b", "3e4760", "566079", "76809a")
SNOW = ramp("5a6f9c", "7f97c2", "a5bbdd", "c6d8ee", "e2eefa", "ffffff")

# ---------------------------------------------------------------- textures
def textures():
    f = paint(np.full((16, 16), .80)+(noise(16, 16, 8, 8, 77)-.5)*.10, K.CREAM, .3); tex("dial", f, emit=1.0)
    tex("black", paint(.32+(noise(32, 32, 8, 8, 78)-.5)*.35, K.IRON, .4))
    K.floorboards(); K.wood("walnut", K.WALNUT, 21, .34, .74); K.wood("oak", K.OAK, 23, .40, .80); K.wood("wood_dark", K.WALNUT, 25, .10, .34)
    K.panelling(); K.wallpaper(); K.brickwork(); K.stonework(); K.drapes()
    for n, p, s in (("wine", K.WINE, 31), ("green", K.GREEN, 32), ("navy", K.NAVY, 33), ("gold", K.GOLD, 34), ("cream", K.CREAM, 35), ("ice", K.MOON, 36)): K.cloth(n, p, s)
    K.atlas(); K.solids()
    v = 0.74+(noise(64, 64, 16, 16, 201)-.5)*.30+(noise(64, 64, 4, 4, 202)-.5)*.10; tex("snow", paint(v, SNOW, .5), v*.5, strength=1.0)
    H, W = 64, 64; v = np.zeros((H, W)); h = np.zeros((H, W))               # slates, with snow caught in the laps
    for r in range(8):
        for c in range(9):
            x0 = c*8-(4 if r % 2 else 0); t = R.uniform(.28, .62)
            for y in range(8):
                for x in range(x0, x0+8):
                    if 0 <= x < W: v[r*8+y, x] = 0.02 if (y == 7 or x == x0) else t+(0.12 if y == 0 else 0); h[r*8+y, x] = .2+y*.09
    a = paint(np.clip(v+(noise(H, W, 2, 2, 203)-.5)*.1, 0, 1), SLATE, .4); m = noise(H, W, 8, 8, 204)+(np.arange(H) % 8 < 3)[:, None]*.16 > .74
    a[m] = paint(np.full((H, W), .72), SNOW, .5)[m]; tex("slate", a, h, strength=.9)
    v = np.zeros((64, 64)); h = np.zeros((64, 64))                             # flagstones
    for r in range(4):
        for c in range(5):
            x0 = c*16-(8 if r % 2 else 0); t = R.uniform(.36, .66)
            v[r*16+1:r*16+16, max(0, x0+1):max(0, min(64, x0+16))] = t; h[r*16+1:r*16+16, max(0, x0+1):max(0, min(64, x0+16))] = .8
    tex("flags", paint(np.clip(v+(noise(64, 64, 4, 4, 205)-.5)*.18, 0, 1), K.STONE, .4), h)
    v = .5+(noise(32, 32, 4, 4, 206)-.5)*.5; tex("leaves", paint(v, K.GREEN, .8), v, strength=1.4)
    f = paint(.32+(noise(32, 32, 4, 4, 207)-.5)*.5, K.GREEN, .8); f[:7] = paint(np.full((7, 32), .75), SNOW, .7); f[7:10][noise(3, 32, 1, 3, 9) > .5] = SNOW[2]; tex("fir", f)
    v = .62+(noise(32, 32, 8, 8, 208)-.5)*.25; tex("quoin", paint(v, K.CREAM, .4), v*.3)
    v = .5+(noise(32, 32, 4, 4, 209)-.5)*.3; tex("path", paint(v, K.STONE, .6), v)
    # lit windows: a warm room behind glass, three ways
    def lit(name, seed, w=20, h=30):
        y = np.linspace(.95, .45, h)[:, None]*np.ones((1, w)); y -= np.abs(np.linspace(-1, 1, w))[None]*.12; a = paint(np.clip(y, 0, 1), K.GOLD, .6)
        q = random.Random(seed)
        a[:, :3] = a[:, -3:] = K.WINE[3]; a[:, 3] = a[:, -4] = K.WINE[2]
        if seed % 3 == 0: a[h-9:, 6:14] = K.WALNUT[3]; a[h-12:h-9, 8:11] = K.WALNUT[2]
        if seed % 3 == 1: a[h-14:, 9:12] = K.WALNUT[2]; a[h-16:h-13, 7:14] = K.GREEN[2]
        for x in (w//2-1, w//2): a[:, x] = K.WALNUT[1]
        for yy in (h//3, 2*h//3): a[yy] = K.WALNUT[1]
        tex(name, (a*np.array([1.0, .90, .74])).astype(np.uint8), emit=1.6)
    for i in range(3): lit(f"lit{i}", i)
    # sky: stars, a big low moon, hills
    H, W = 160, 384; yy, xx = np.mgrid[0:H, 0:W]; v = .03+.42*(yy/H)**1.6; d = np.hypot(xx-272, yy-44); v += np.clip(1-d/90, 0, 1)**2*.42
    a = paint(np.clip(v, 0, 1), K.MOON, .8); q = np.random.default_rng(4)
    for _ in range(420):
        y, x = q.integers(0, H-40), q.integers(0, W); a[y, x] = K.MOON[q.integers(3, 6)]
    a[d < 17] = (255, 250, 228)
    for (cx, cy, r) in ((266, 38, 4), (278, 50, 3), (270, 53, 2)): a[(np.hypot(xx-cx, yy-cy) < r)] = (232, 226, 206)
    for base, amp, col, k in ((118, 9, K.MOON[1], 31), (132, 7, K.MOON[0], 17)):
        ridge = base+amp*np.sin(np.arange(W)/k)+3*np.sin(np.arange(W)/5.3+k); a[yy > ridge[None]] = col
    tex("night", a, emit=1.0)
    tex("fire", paint(np.clip(np.linspace(1, .25, 16)[:, None]+(noise(16, 16, 4, 2, 211)-.5)*.5, 0, 1), K.FIRE, .5), emit=1.8)
    tex("glass", paint(np.full((16, 16), .55)+(noise(16, 16, 8, 8, 212)-.5)*.2, K.MOON, .4), emit=.35)
    f = np.zeros((32, 32, 3), np.uint8); f[:] = K.MOON[3]; al = np.zeros((32, 32), bool)                          # glazing: bars only, so you see in
    al[:, :2] = al[:, 15:17] = True; al[:2] = al[15:17] = True; f[:, 0] = f[0] = K.MOON[5]; f[:, 15] = f[15] = K.MOON[4]; tex("glazing", f, cutout=al, emit=.12)

# ---------------------------------------------------------------- the house
RW, RH, RD = 3.4, 2.15, 2.7; X = (-3.4, 0.0, 3.4); FRONT, BACK = -RD/2, RD/2; HW = RW*1.5
def sheet(g, t, pts, n, cut=.45):
    W, H = K.TEX[t]["w"]/PPU, K.TEX[t]["h"]/PPU; a, b = math.dist(pts[0], pts[1])/W, math.dist(pts[0], pts[3])/H
    l = math.sqrt(sum(q*q for q in n)); g.quad(t, pts, tuple(q/l for q in n), [(0, 0), (a, 0), (a, b), (0, b)], cut)

def room(name, cx, y, floor, wall, wains=None):
    g = Group(f"room_{name}", cx, 0); w = RW/2-.075; f = y+.008          # clear of the slabs, or they flicker
    sheet(g, floor, [(-w, f, FRONT-.08), (w, f, FRONT-.08), (w, f, BACK), (-w, f, BACK)], (0, 1, 0)); t = y+RH-.10
    sheet(g, wall, [(-w, y, BACK), (w, y, BACK), (w, t, BACK), (-w, t, BACK)], (0, 0, -1))
    sheet(g, wall, [(-w, y, FRONT), (-w, y, BACK), (-w, t, BACK), (-w, t, FRONT)], (1, 0, 0)); sheet(g, wall, [(w, y, BACK), (w, y, FRONT), (w, t, FRONT), (w, t, BACK)], (-1, 0, 0))
    if wains:
        sheet(g, wains, [(-w, y, BACK-.02), (w, y, BACK-.02), (w, y+.62, BACK-.02), (-w, y+.62, BACK-.02)], (0, 0, -1)); g.box("walnut", 0, y+.62, BACK-.04, 2*w, .05, .07, occ=False)
    g.box("walnut", 0, t-.08, BACK-.05, 2*w, .08, .1, occ=False); return g

def structure():
    g = Group("house"); T = .12
    for y in (0, RH, 2*RH):
        g.box("quoin", 0, y-.10, 0, 2*HW+.24, .10, RD+.20, cut=.6)
    for x in (-HW, -RW/2, RW/2, HW): g.box("brick" if abs(x) == HW else "walnut", x, 0, .02, T, 2*RH-.1, RD, cut=.5)
    g.box("brick", 0, 0, BACK+.08, 2*HW+.12, 2*RH, .12)
    g.box("quoin", 0, 2*RH, 0, 2*HW+.5, .12, RD+.5, cut=.6); g.box("stone", 0, -.42, 0, 2*HW+.5, .32, RD+.42, cut=.6)
    # roof: long ridge, hipped ends, snow along the edge and the ridge
    y0, y1 = 2*RH+.12, 2*RH+2.35; a, b, r = HW+.30, RD/2+.30, HW-1.05; s = Group("roof")
    sheet(s, "slate", [(-a, y0, -b), (a, y0, -b), (r, y1, 0), (-r, y1, 0)], (0, b, -(y1-y0)), .5); sheet(s, "slate", [(a, y0, b), (-a, y0, b), (-r, y1, 0), (r, y1, 0)], (0, b, y1-y0), .8)
    sheet(s, "slate", [(-a, y0, b), (-a, y0, -b), (-r, y1, 0), (-r, y1, 0)], (-(y1-y0), a-r, 0), .5); sheet(s, "slate", [(a, y0, -b), (a, y0, b), (r, y1, 0), (r, y1, 0)], (y1-y0, a-r, 0), .5)
    s.box("snow", 0, y1-.07, 0, 2*r+.16, .13, .22); s.box("snow", 0, y0-.02, -b-.01, 2*a, .09, .16, cut=.6)
    # two tall cross-gables, each with a pair of windows, and small dormers between
    for sx in (-1, 1):
        gx = sx*3.55; s.box("brick", gx, y0-.10, -b+.42, 2.0, .95, .86, cut=.4); gable(s, gx, y0+.82, -b+.02, 2.36, 1.75, 1.9, face="brick")
        for wx, t in ((-.40, "lit0"), (.40, "lit2")): window(s, gx+wx, y0+.12, -b-.01, t, w=.44, h=.74)
        s.box("quoin", gx, y0+1.30, -b+.06, .40, .52, .06); s.quad("lit1", [(gx-.14, y0+1.36, -b+.02), (gx+.14, y0+1.36, -b+.02), (gx+.14, y0+1.76, -b+.02), (gx-.14, y0+1.76, -b+.02)], (0, 0, -1), [(.2, .3), (.8, .3), (.8, .9), (.2, .9)])
        spike(s, gx, y0+2.50, -b+.06, .5)
        dx = sx*1.72; dz = -b+.26; s.box("quoin", dx, y0+.16, dz+.35, .58, .66, .8); w, h = .32, .48
        s.quad("lit1", [(dx-w/2, y0+.24, dz-.06), (dx+w/2, y0+.24, dz-.06), (dx+w/2, y0+.24+h, dz-.06), (dx-w/2, y0+.24+h, dz-.06)], (0, 0, -1), [(0, 0), (1, 0), (1, 1), (0, 1)]); gable(s, dx, y0+.80, dz-.12, .80, .55, 1.2)
        spike(s, sx*r, y1-.05, 0, .45)
    for cx, cz, h in ((-4.75, .55, 2.35), (-2.35, .75, 2.05), (2.35, .75, 2.05), (4.75, .55, 2.35)):       # chimneys
        yy = y0+.55; s.box("brick", cx, yy, cz, .52, h, .46, cut=.4); s.box("quoin", cx, yy+h, cz, .64, .09, .58); s.box("snow", cx, yy+h+.09, cz, .60, .07, .54)
        for o in (-.13, .13): s.box("brick", cx+o, yy+h+.12, cz, .15, .24, .15)
    # the clock tower, over the front doors
    t = Group("clocktower", 0, -.62); tw = 1.75; base = 2*RH+.02; th = 3.15; f = -tw/2
    t.box("brick", 0, base, 0, tw, th, tw, cut=.4)
    for sx in (-1, 1):
        for k in range(8): t.box("quoin", sx*(tw/2-.10), base+.10+k*.39, f+.02, .30 if k % 2 else .20, .27, .10, occ=False)
    t.box("quoin", 0, base+1.12, 0, tw+.14, .10, tw+.14); t.box("snow", 0, base+1.22, 0, tw+.12, .04, tw+.12, occ=False)
    for wx in (-.36, .36): window(t, wx, base+.22, f, "lit1", w=.38, h=.68)
    cy = base+2.14; n = 20                                          # one big face, lit from inside
    for k in range(n):
        a0, a1 = k/n*2*math.pi, (k+1)/n*2*math.pi; q = lambda R_, a_, z_: (R_*math.cos(a_), cy+R_*math.sin(a_), z_)
        t.quad("quoin", [q(.66, a0, f-.03), q(.78, a0, f-.03), q(.78, a1, f-.03), q(.66, a1, f-.03)], (0, 0, -1), [(0, 0), (.1, 0), (.1, .1), (0, .1)])
        t.quad("dial", [q(0, a0, f-.035), q(.66, a0, f-.035), q(.66, a1, f-.035), q(0, a1, f-.035)], (0, 0, -1), [(.5, .5), (.5, .9), (.6, .9), (.5, .5)])
    for k in range(12):
        a_ = k/12*2*math.pi; t.box("iron", .55*math.cos(a_), cy+.55*math.sin(a_)-.04, f-.05, .055, .08 if k % 3 else .13, .02, occ=False)
    # nine o'clock, more or less. In pieces of their own, because once somebody has wound it they go round
    Group("clockhand_minute", 0, -.62+f-.07).box("iron", 0, cy, 0, .05, .46, .02, occ=False)
    Group("clockhand_hour", 0, -.62+f-.07).box("iron", -.15, cy-.025, 0, .32, .055, .02, occ=False); t.box("brass", 0, cy-.045, f-.09, .09, .09, .02, occ=False)
    HALO(0, cy, -.62+f-.2, 1.25)
    t.box("quoin", 0, base+th-.05, 0, tw+.26, .14, tw+.26); t.box("snow", 0, base+th+.09, 0, tw+.24, .05, tw+.24)
    p = base+th+.12
    for sx in (-1, 1):
        for sz in (-1, 1): t.box("quoin", sx*(tw/2), p, sz*(tw/2), .20, .42, .20); spike(t, sx*(tw/2), p+.42, sz*(tw/2), .34)
    q = tw/2+.02; top = p+3.0
    for ax in range(4):
        c, n_ = [(1, 0), (0, 1), (-1, 0), (0, -1)][ax]; rot = lambda x, y, z: (x*c+z*n_, y, -x*n_+z*c)
        sheet(t, "slate", [rot(-q, p, -q), rot(q, p, -q), rot(.52, p+1.0, -.52), rot(-.52, p+1.0, -.52)], rot(0, q-.52, -1.0), .5)
        sheet(t, "slate", [rot(-.52, p+1.0, -.52), rot(.52, p+1.0, -.52), rot(.03, top, -.03), rot(-.03, top, -.03)], rot(0, .5, -(top-p-1.0)), .5)
    spike(t, 0, top-.05, 0, .75); t.box("brass", .10, top+.36, 0, .36, .05, .03, occ=False)

def HALO(x, y, z, r): K.HALOS.append(dict(g="", x=x, y=y, z=z, r=r))
def spike(g, x, y, z, h):
    """An iron finial, with a ball a third of the way up."""
    g.box("iron", x, y, z, .05, h, .05, occ=False); g.box("iron", x, y+h*.30, z, .11, .10, .11, occ=False); g.box("snow", x, y, z, .15, .05, .15, occ=False)

def car():
    """Somebody has arrived. Black, long-nosed, and older than the detective."""
    g = Group("car", 4.35, -5.6); y = -.42
    g.box("black", .10, y+.22, 0, 2.05, .26, .78, cut=.4); g.box("black", .55, y+.48, 0, 1.12, .24, .72); g.box("black", -.62, y+.48, 0, .92, .12, .50); g.box("iron", -1.10, y+.24, 0, .06, .34, .42)
    g.box("wood_dark", .50, y+.72, 0, .98, .30, .66); g.box("black", .50, y+1.02, 0, 1.08, .07, .74); g.box("snow", .50, y+1.09, 0, 1.02, .05, .68); g.box("snow", -.60, y+.60, 0, .84, .035, .44, occ=False)
    for wx in (.22, .74): g.box("ice", wx, y+.76, -.335, .36, .22, .02, occ=False)
    for wx in (-.66, .86):
        for sz in (-1, 1):
            g.box("iron", wx, y, sz*.40, .46, .46, .12); g.box("cream", wx, y+.09, sz*.465, .28, .28, .02, occ=False); g.box("iron", wx, y+.17, sz*.48, .12, .12, .02, occ=False); g.box("black", wx, y+.42, sz*.41, .62, .08, .18, occ=False)
    for sz in (-.26, .26): g.box("brass", -1.13, y+.44, sz, .10, .16, .16); g.box("glow", -1.19, y+.47, sz, .03, .10, .10, occ=False)
    g.box("black", .10, y+.16, -.44, 1.2, .05, .14, occ=False)

def gable(g, cx, y, z, w, h, depth, face="quoin"):
    """A little pitched roof, end-on to us."""
    tz = K.TEX[face]
    g.quad(face, [(cx-w/2+.08, y, z+.08), (cx+w/2-.08, y, z+.08), (cx, y+h-.06, z+.08), (cx, y+h-.06, z+.08)], (0, 0, -1), [(0, 0), (w, 0), (w/2, h), (w/2, h)])
    for sx in (-1, 1):
        l = math.hypot(w/2, h); n = (sx*h/l, w/2/l, 0)
        sheet(g, "slate", [(cx+sx*w/2, y-.02, z if sx < 0 else z+depth), (cx+sx*w/2, y-.02, z+depth if sx < 0 else z), (cx, y+h, z+depth if sx < 0 else z), (cx, y+h, z if sx < 0 else z+depth)], n, .5)
        for k in range(8):                                     # snow on the bargeboard
            f = (k+.5)/8; g.box("snow", cx+sx*w/2*(1-f), y+h*f-.05, z-.02, w/16+.03, .09, .10, occ=False)

def window(g, x, y, z, lit, w=.62, h=.95, wreath=False):
    g.box("quoin", x, y-.07, z-.04, w+.24, h+.16, .09, occ=False)
    g.quad(lit, [(x-w/2, y, z-.09), (x+w/2, y, z-.09), (x+w/2, y+h, z-.09), (x-w/2, y+h, z-.09)], (0, 0, -1), [(0, 0), (1, 0), (1, 1), (0, 1)])
    g.box("quoin", x, y-.12, z-.10, w+.32, .07, .18); g.box("snow", x, y-.05, z-.11, w+.28, .05, .16, occ=False); g.box("quoin", x, y+h+.05, z-.07, w+.34, .10, .14); g.box("snow", x, y+h+.15, z-.07, w+.30, .04, .13, occ=False)

def facade():
    """Two halves, hinged at the corners, meeting between the front doors."""
    z = FRONT-.10
    for side, name in ((-1, "door_left"), (1, "door_right")):
        g = Group(name, side*(HW+.06), z); m = lambda x: x-side*(HW+.06)       # author in house space
        w = HW+.05; cx = m(side*w/2)
        g.box("brick", cx, 0, 0, w, 2*RH, .14, cut=.4, grain="xk"); K.OCC and None
        sheet(g, "wallpaper", [(cx+w/2, .02, .075), (cx-w/2, .02, .075), (cx-w/2, 2*RH-.02, .075), (cx+w/2, 2*RH-.02, .075)], (0, 0, 1), .8)
        g.box("stone", cx, 0, -.05, w, .36, .16, cut=.4); g.box("quoin", cx, RH-.08, -.05, w, .13, .16); g.box("snow", cx, RH+.05, -.06, w, .035, .14, occ=False)
        for k in range(9): g.box("quoin", m(side*(HW-.02-(.05 if k % 2 else 0))), .38+k*.42, -.05, .36 if k % 2 else .26, .30, .10, occ=False)
        for wx, yy, l in ((4.15, .66, 0), (2.75, .66, 1), (4.15, RH+.52, 2), (2.75, RH+.52, 0), (.62, RH+.52, 1)): window(g, m(side*wx), yy, -.07, f"lit{(l+(side > 0)) % 3}")
        # half a portico each: door leaf, column, half a roof, half the steps
        g.box("quoin", m(side*.62), 0, -.08, .16, 1.62, .12); g.box("quoin", m(side*.35), 1.58, -.08, .72, .14, .12)
        g.box("wine", m(side*.275), .04, -.09, .53, 1.52, .06)
        for yy, hh in ((.16, .52), (.80, .30)): g.box("wood_dark", m(side*.275), yy, -.125, .36, hh, .02, occ=False)
        g.quad(f"lit1", [(m(side*.275)-.16, 1.18, -.14), (m(side*.275)+.16, 1.18, -.14), (m(side*.275)+.16, 1.46, -.14), (m(side*.275)-.16, 1.46, -.14)], (0, 0, -1), [(.2, .4), (.8, .4), (.8, .8), (.2, .8)])
        g.box("brass", m(side*.08), .74, -.15, .05, .08, .05)
        for k in range(12):                                    # wreath
            a = k/12*2*math.pi; g.box("green", m(side*.275)+.13*math.cos(a), .95+.13*math.sin(a), -.16, .08, .08, .05, occ=False)
        g.box("wine", m(side*.275), .78, -.20, .10, .08, .04, occ=False)
        g.box("quoin", m(side*.95), 0, -.72, .26, .10, .26); g.box("quoin", m(side*.95), .10, -.72, .17, 1.62, .17, grain="y"); g.box("quoin", m(side*.95), 1.72, -.72, .26, .10, .26)
        g.box("quoin", m(side*.56), 1.82, -.44, 1.12, .16, .88); g.box("snow", m(side*.56), 1.98, -.44, 1.08, .08, .84)
        g.box("brass", m(side*.80), 1.42, -.16, .10, .20, .10); g.box("glow", m(side*.80), 1.45, -.17, .075, .13, .10, occ=False)
        # holly along the band
        for k in range(15): g.box("leaves", m(side*(1.35+k*.26)), RH-.13+.05*math.cos(k*math.pi/2), -.15, .24, .11, .08, occ=False)
        for k in range(8): g.box("glow", m(side*(1.45+k*.50)), RH-.10, -.205, .045, .045, .03, occ=False)
    s = Group("steps", 0, FRONT-.50)
    for k in range(3): s.box("stone", 0, -.42+k*.13, -.62+k*.20, 2.6-k*.15, .14, 1.0, cut=.4)
    s.box("stone", 0, -.05, .05, 2.3, .05, .80)

# ---------------------------------------------------------------- what is in the rooms
def shelf(g, x, y, w, h, n=3, z=None, d=.26):
    z = BACK-.16 if z is None else z; g.box("walnut", x-w/2, y, z, .05, h, d, grain="y"); g.box("walnut", x+w/2, y, z, .05, h, d, grain="y"); g.box("walnut", x, y+h, z, w+.12, .05, d+.05)
    g.quad("wood_dark", [(x-w/2, y, z+d/2-.02), (x+w/2, y, z+d/2-.02), (x+w/2, y+h, z+d/2-.02), (x-w/2, y+h, z+d/2-.02)], (0, 0, -1), [(0, 0), (.4, 0), (.4, .8), (0, .8)])
    st = h/n
    for i in range(n):
        g.box("walnut", x, y+i*st, z, w, .04, d); xx = x-w/2+.04
        while xx < x+w/2-.09:
            sp, ww, hh = K.R.choice(K.SPINES); ww = ww/PPU*.62; hh = min(hh/PPU*.62, st-.08); g.box("wood_dark", xx+ww/2, y+i*st+.04, z-.02, ww-.004, hh, d*.7, front=sp, top="pages", occ=False); xx += ww
def table(g, t, x, y, z, w, h, d):
    g.box(t, x, y+h-.05, z, w, .05, d)
    for sx in (-1, 1):
        for sz in (-1, 1): g.box(t, x+sx*(w/2-.05), y, z+sz*(d/2-.05), .05, h-.05, .05, grain="y")
def hearth(g, x, y, w=.95):
    z = BACK-.16
    for sx in (-1, 1): g.box("stone", x+sx*(w/2-.09), y, z, .18, .72, .34)
    g.box("stone", x, y+.60, z, w, .14, .34); g.box("walnut", x, y+.74, z-.03, w+.16, .06, .42); g.box("brick", x, y+.80, z+.06, w-.1, RH-.92, .22, cut=.4)
    g.quad("fire", [(x-w/2+.18, y, z+.04), (x+w/2-.18, y, z+.04), (x+w/2-.18, y+.42, z+.04), (x-w/2+.18, y+.42, z+.04)], (0, 0, -1), [(0, 0), (1, 0), (1, 1), (0, 1)]); g.box("wood_dark", x, y, z-.05, w-.45, .10, .10, occ=False)
def mat(g, t, x, y, z, w, d, edge="gold"):
    y += .010; g.box(edge, x, y, z, w, .012, d, occ=False); g.box(t, x, y+.006, z, w-.12, .012, d-.12, occ=False)
def chair(g, t, x, y, z, s=.62, back=1):
    g.box(t, x, y+.10*s, z, .5*s, .30*s, .5*s); g.box(t, x, y+.40*s, z+back*.2*s, .5*s, .5*s, .12*s)
    for sx in (-1, 1): g.box(t, x+sx*.26*s, y+.2*s, z, .10*s, .36*s, .5*s)

def rooms():
    U = RH
    g = room("study", X[2], 0, "floor", "wallpaper", "panelling"); hearth(g, .85, 0); shelf(g, -.95, 0, 1.1, 1.55); mat(g, "wine", -.1, .004, -.35, 1.9, 1.1); table(g, "walnut", -.1, 0, .25, .95, .46, .42)
    g.box("green", .18, .46, .25, .20, .20, .10); g.box("wax", -.25, .46, .22, .16, .02, .12, occ=False); chair(g, "wine", 1.15, 0, -.35)
    g = room("home", X[1], 0, "floor", "wine", "panelling"); hearth(g, 0, 0, 1.05); mat(g, "navy", 0, .004, -.35, 2.3, 1.3); chair(g, "green", -.78, 0, .10); chair(g, "green", .78, 0, .10); shelf(g, -1.22, 0, .72, 1.5); table(g, "oak", 0, 0, -.40, .60, .30, .36); g.box("cream", 0, .30, -.40, .22, .02, .16, occ=False)
    tx = 1.22; g.box("wine", tx, 0, .62, .26, .18, .26)                        # their tree
    for k in range(4): fir_tier(g, tx, .16+k*.30, .62, .40-k*.085, .42, "leaves")
    g.box("glow", tx, 1.52, .62, .09, .09, .09, occ=False)
    for k in range(16): a = k*2.4; r = .36-.020*k; g.box(["glow", "wine", "gold", "ice"][k % 4], tx+r*math.cos(a), .28+k*.072, .62+r*math.sin(a), .05, .05, .05, occ=False)
    for k, (bx, bz, c) in enumerate(((.95, .38, "wine"), (1.28, .28, "gold"), (1.08, .22, "navy"))): g.box(c, bx, 0, bz, .17, .13+.03*k, .15); g.box("cream", bx, 0, bz-.004, .03, .135+.03*k, .155, occ=False)
    g = room("hall", X[0], 0, "flags", "stone"); mat(g, "navy", 0, .004, -.2, .8, 2.2)
    for sx in (-1, 1):
        g.box("navy", sx*.95, .80, BACK-.04, .42, 1.0, .04); g.box("gold", sx*.95, 1.05, BACK-.07, .16, .36, .02, occ=False); g.box("brass", sx*.95, 1.80, BACK-.05, .52, .04, .06)
        g.box("iron", sx*1.25, 0, .35, .07, .42, .07); g.box("iron", sx*1.25, .42, .35, .30, .10, .30); g.box("fire", sx*1.25, .50, .35, .20, .20, .20, occ=False); g.box("oak", sx*1.30, 0, -.55, .40, .34, .40)
    table(g, "oak", 0, 0, .62, 1.3, .50, .42); g.box("cream", 0, 1.0, BACK-.05, .50, .40, .04)
    for k, c in enumerate(("wine", "navy", "green", "gold")): g.box(c, -.42+k*.28, .50, .62, .13, .13, .13)
    g = room("backstage", X[0], U, "floor", "wood_dark")
    for sx in (-1, 1):
        for k in range(5): g.box("drapes", sx*(1.5-k*.13), U, .55+(.05 if k % 2 else 0), .14, RH-.24, .10, grain="y")
    for k in range(9): g.box("wine", -1.4+k*.35, U+RH-.40-(.05 if k % 2 else 0), .48, .36, .30, .10, occ=False)
    g.box("walnut", .10, U+.42, 1.10, .80, 1.05, .06); g.box("ice", .10, U+.48, 1.06, .66, .92, .02, occ=False); table(g, "walnut", .10, U, .92, .90, .42, .34)
    for k in range(5):
        for sx in (-1, 1): g.box("glow", .10+sx*.37, U+.55+k*.20, 1.04, .055, .055, .05, occ=False)
    g.box("oak", -1.0, U, -.45, .46, .40, .40); g.box("oak", -.92, U+.40, -.42, .32, .28, .30); g.box("wine", 1.05, U, -.50, .52, .36, .36)
    g = room("lecture", X[1], U, "flags", "navy", "panelling"); g.box("walnut", 0, U+.72, BACK-.05, 1.70, .92, .05); g.box("green", 0, U+.78, BACK-.08, 1.58, .80, .02, occ=False)
    q = random.Random(2)
    for r in range(4): g.box("cream", -.35+q.uniform(-.15, .15), U+1.40-r*.15, BACK-.10, q.uniform(.4, .75), .025, .01, occ=False)
    g.box("cream", .52, U+.95, BACK-.10, .28, .025, .01, occ=False); g.box("cream", .52, U+1.25, BACK-.10, .28, .025, .01, occ=False)
    g.box("walnut", .80, U, .60, .40, .66, .30); table(g, "walnut", -.35, U, .72, .9, .42, .32); g.box("glow", -.62, U+.42, .72, .05, .14, .05, occ=False)
    for r in range(2):
        for k in range(4): g.box("oak", -.98+k*.65, U+.20, -.20-r*.62, .44, .05, .22); g.box("oak", -.98+k*.65, U, -.20-r*.62, .30, .20, .10); g.box("oak", -.98+k*.65, U+.25, -.32-r*.62, .44, .24, .04)
    g = room("workshop", X[2], U, "flags", "brick"); hearth(g, 1.0, U, .85); table(g, "oak", -.45, U, .75, 1.55, .50, .46); g.box("iron", .30, U, -.15, .30, .28, .20); g.box("iron", .30, U+.28, -.15, .46, .12, .18)
    c = K.REG["clock"]
    for k, (x, y, s) in enumerate(((-1.2, 1.12, .9), (-.72, 1.28, .75), (-.28, 1.08, .85), (.18, 1.26, .7))):
        w, h = c[2]/PPU*s*.62, c[3]/PPU*s*.62; g.box("walnut", x, U+y, BACK-.07, w, h, .10, front="clock")
    for k in range(6): g.box(["brass", "iron", "gold"][k % 3], -1.05+k*.24, U+.50, .72+.06*(k % 2), .12, .07+.04*(k % 3), .12)
    g.box("oak", -1.25, U, -.5, .40, .34, .36); chair(g, "walnut", -.45, U, .20, .5, -1)

def fir_tier(g, x, y, z, r, h, t):
    for ax in range(4):
        c, n = [(1, 0), (0, 1), (-1, 0), (0, -1)][ax]; rot = lambda a, b, d: (x+a*c+d*n, b, z-a*n+d*c)
        nx, ny, nz = rot(0, 0, -h); l = math.hypot(h, r); k = .10
        g.quad(t, [rot(-r, y, -r), rot(r, y, -r), rot(r*k, y+h, -r*k), rot(-r*k, y+h, -r*k)], ((nx-x)/l*1.0, r/l, (nz-z)/l*1.0), [(0, 0), (r*2, 0), (r*1.1, 1), (r*.9, 1)])
    K.OCC.append((x-r*.5, y, z-r*.5, x+r*.5, y+h, z+r*.5)); K.OWNER.append(g.name)

def greenhouse():
    cx = -HW-2.06; W, D, H = 3.7, 2.5, 1.75; g = Group("greenhouse", cx, 0); a, b = W/2, D/2; Y = 2.75
    g.box("stone", 0, -.42, 0, W+.2, .40, D+.2, cut=.5); sheet(g, "path", [(-a, -.01, -b), (a, -.01, -b), (a, -.01, b), (-a, -.01, b)], (0, 1, 0))
    def pane(g, p, n): sheet(g, "glazing", p, n, 0)
    pane(g, [(-a, .36, b), (a, .36, b), (a, H, b), (-a, H, b)], (0, 0, -1)); pane(g, [(-a, .36, b), (-a, .36, -b), (-a, H, -b), (-a, H, b)], (-1, 0, 0))
    pane(g, [(-a-.06, H, -b-.06), (a, H, -b-.06), (a, Y, 0), (-a-.06, Y, 0)], (0, b, -1)); pane(g, [(a, H, b), (-a-.06, H, b), (-a-.06, Y, 0), (a, Y, 0)], (0, b, 1))
    g.box("quoin", 0, 0, b, W, .36, .10); g.box("quoin", -a, 0, 0, .10, .36, D); g.box("ice", 0, Y-.03, 0, W+.12, .07, .08); g.box("snow", 0, Y+.03, 0, W+.1, .06, .16)
    for x in (-a, 0, a): g.box("ice", x, .0, -b, .07, H, .07, grain="y"); g.box("ice", x, 0, b, .07, H, .07, grain="y")
    g.box("ice", 0, H-.03, -b, W+.06, .07, .08); q = random.Random(6)
    for x, z, w in ((-1.35, .85, .8), (-.35, .95, .9), (.75, .90, .9), (-1.45, -.35, .5), (1.25, -.2, .6)):   # beds and bushes
        g.box("oak", x, 0, z, w, .22, .42)
        for k in range(int(w*9)): s = q.uniform(.14, .30); g.box("leaves", x+q.uniform(-w/2+.06, w/2-.06), .18+q.uniform(0, .20), z+q.uniform(-.14, .14), s, s, s, occ=False)
        for k in range(int(w*7)): g.box(q.choice(["wine", "gold", "cream", "ice"]), x+q.uniform(-w/2+.05, w/2-.05), .40+q.uniform(0, .22), z+q.uniform(-.20, .10), .055, .055, .055, occ=False)
    for x, z, h in ((-.85, .55, 1.0), (.30, .60, 1.15)):                                                      # little trees
        g.box("brick", x, 0, z, .28, .24, .28); g.box("walnut", x, .24, z, .07, h-.45, .07, grain="y")
        for k in range(14): s = q.uniform(.18, .34); g.box("leaves", x+q.uniform(-.24, .24), h-.30+q.uniform(0, .42), z+q.uniform(-.20, .20), s, s, s, occ=k == 0)
        for k in range(6): g.box("gold", x+q.uniform(-.30, .30), h-.20+q.uniform(0, .42), z-.26, .07, .07, .07, occ=False)
    d = Group("door_glass", cx-a, -b-.02); pane(d, [(0, .36, 0), (W, .36, 0), (W, H, 0), (0, H, 0)], (0, 0, -1)); d.box("quoin", W/2, 0, 0, W, .36, .10)
    for x in (0.03, W/3, 2*W/3, W-.03): d.box("ice", x, .36, 0, .05, H-.36, .06, grain="y", occ=False)
    d.box("ice", W/2, 1.05, 0, W, .05, .06, occ=False); d.box("snow", W/2, .36, -.02, W, .04, .10, occ=False)

def grounds():
    g = Group("ground_kit"); y = -.42
    sheet(g, "snow", [(-24, y, -30), (24, y, -30), (24, y, 9), (-24, y, 9)], (0, 1, 0), 1.2)
    sheet(g, "path", [(-.85, y+.012, -30), (.85, y+.012, -30), (.85, y+.012, -2.2), (-.85, y+.012, -2.2)], (0, 1, 0), .5)
    n = 28                                                                                # a turning circle round the fountain
    for k in range(n):
        a0, a1 = k/n*2*math.pi, (k+1)/n*2*math.pi; p = lambda r, a: (r*math.cos(a), y+.014, -5.6+r*math.sin(a))
        g.quad("path", [p(1.15, a0), p(2.5, a0), p(2.5, a1), p(1.15, a1)], (0, 1, 0), [(0, 0), (1.3, 0), (1.3, .6), (0, .6)])
    s = Group("sky_kit", 0, 26); s.quad("night", [(-44, -8, 0), (44, -8, 0), (44, 28.6, 0), (-44, 28.6, 0)], (0, 0, -1), [(0, 0), (1, 0), (1, 1), (0, 1)])
    # more night: either side for the views that look along the house, and
    # above for a phone held upright. A moonless corner of the same sky.
    for sx in (-1, 1): s.quad("night", [(sx*88-44, -8, 0), (sx*88+44, -8, 0), (sx*88+44, 28.6, 0), (sx*88-44, 28.6, 0)], (0, 0, -1), [(0, 0), (.6, 0), (.6, 1), (0, 1)])
    for r in range(7):
        for c in range(12):
            x, y0_, u = -132+22*c, 28.6+9.4*r, .05*((r*5+c*3) % 7)
            s.quad("night", [(x, y0_, 0), (x+22, y0_, 0), (x+22, y0_+9.4, 0), (x, y0_+9.4, 0)], (0, 0, -1), [(u, .74), (u+.25, .74), (u+.25, .995), (u, .995)])
    f = Group("fountain", 0, -5.6); f.box("stone", 0, y, 0, 1.7, .30, 1.7, cut=.4); f.box("ice", 0, y+.30, 0, 1.46, .03, 1.46, occ=False); f.box("stone", 0, y+.3, 0, .26, .72, .26); f.box("stone", 0, y+1.0, 0, .86, .12, .86); f.box("snow", 0, y+1.12, 0, .78, .08, .78); f.box("stone", 0, y+1.2, 0, .14, .34, .14); f.box("snow", 0, y+1.54, 0, .20, .10, .20)
    for sx in (-1, 1):
        f.box("snow", sx*.80, y+.30, 0, .14, .06, 1.7); f.box("snow", 0, y+.30, sx*.80, 1.7, .06, .14)
    q = random.Random(9)
    for sx in (-1, 1):
        for k, z in enumerate((-3.4, -8.3, -11.6)):                                       # lamps up the drive
            l = Group(f"lamp_{'l' if sx < 0 else 'r'}{k}", sx*(1.35 if k else 2.9), z); l.box("iron", 0, y, 0, .20, .12, .20); l.box("iron", 0, y+.12, 0, .07, 1.35, .07); l.box("iron", 0, y+1.47, 0, .24, .05, .24); l.box("glow", 0, y+1.52, 0, .16, .24, .16, occ=False); l.box("iron", 0, y+1.76, 0, .26, .06, .26); l.box("snow", 0, y+1.82, 0, .22, .05, .22)
        h = Group(f"hedge_{sx}", sx*4.4, -3.1); h.box("leaves", 0, y, 0, 3.9, .52, .46, cut=.5); h.box("snow", 0, y+.52, 0, 3.86, .09, .44, cut=.5)
        w = Group(f"wall_{sx}", sx*6.6, -13.0); w.box("brick", 0, y, 0, 10.2, .80, .30, cut=.6); w.box("snow", 0, y+.80, 0, 10.2, .10, .36, cut=.6)
        for k in range(34): w.box("iron", -5.0+k*.30, y+.86, 0, .04, .58, .04, occ=False)
        w.box("iron", 0, y+1.32, 0, 10.2, .04, .05, occ=False)
        p = Group(f"pier_{sx}", sx*1.32, -13.0); p.box("brick", 0, y, 0, .52, 1.95, .52, cut=.4); p.box("quoin", 0, y+1.95, 0, .66, .12, .66); p.box("snow", 0, y+2.07, 0, .60, .10, .60); p.box("glow", 0, y+2.17, 0, .22, .26, .22, occ=False); p.box("iron", 0, y+2.43, 0, .30, .06, .30)
    for x, z, s in ((-10.6, -4.2, 1.5), (-9.3, -7.6, 1.15), (-7.4, -10.4, 1.35), (-5.2, -6.9, .8), (9.6, -3.4, 1.55), (8.0, -6.4, 1.1), (9.4, -10.6, 1.4), (10.8, -8.6, 1.3), (8.9, -6.9, .8), (-12.6, 1.0, 1.9), (12.0, 1.2, 1.9), (-10.4, 4.2, 2.2), (10.4, 4.6, 2.2), (-14.8, -7.5, 1.7), (14.6, -5.8, 1.8)):
        t = Group(f"fir_{x}", x, z); t.box("wood_dark", 0, y, 0, .22*s, .5*s, .22*s)
        for k in range(4): fir_tier(t, 0, y+(.32+k*.62)*s, 0, (.92-k*.20)*s, .95*s, "fir")

if __name__ == "__main__":
    textures(); K.GROUPS.clear(); K.OCC.clear(); K.OWNER.clear(); K.HALOS.clear()
    structure(); facade(); rooms(); greenhouse(); grounds(); car()
    K.bake("mansion", walls=((1, -.42),), loose=("door_",))
