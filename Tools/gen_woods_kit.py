#!/usr/bin/env python3
"""
Out of the garden gate, on New Year's Eve. Three places, and the last chapter.

    garden -- the woods -- the ring -- the clock

The woods and the ring are lit by almost nothing on purpose. Freddie carries a
lantern, it throws real shadows, and what you can find depends on where he is
standing. So a tree in here is mostly there to have a shadow.

    python3 Tools/gen_woods_kit.py            all three
    python3 Tools/gen_woods_kit.py ring       one

Everything is made out of the things the other rooms are made out of. The folder
is its own, so nothing already finished is touched.
"""
import math, random, sys
from pathlib import Path
import numpy as np
import case_kit as C
import gen_case_rooms as Rooms
import gen_home_kit as H
import gen_house_kit as M
import gen_study_kit as K
from case_kit import art, lamp, look, ramp, paint, noise, tex, region, Group, REG, TEX, PPU

ART = Path(__file__).resolve().parent.parent/"Assets/_Project/Art/Rooms/HouseWoods"
AMBER, FLAME, MOONLIT = (1, .70, .36), (1, .50, .20), (.50, .64, 1.0)
SN = ramp("5f74a6", "86a0cc", "aec3e4", "cfdff2", "e9f2fb", "ffffff")

# ---------------------------------------------------------------- small drawings
INKS = {".": None, "k": (24, 20, 30), "g": (74, 140, 70), "G": (112, 184, 88), "l": (176, 220, 120), "w": (246, 246, 240), "y": (240, 190, 70), "b": (112, 84, 62), "B": (158, 124, 92), "c": (214, 196, 168),
        "r": (196, 52, 48), "p": (112, 82, 160), "P": (150, 116, 196), "o": (214, 122, 44), "s": (150, 158, 176), "d": (70, 56, 46), "a": (236, 176, 74)}
FROG = """
..kkk.....kkk..
.kwwGk...kGwwk.
.kwkGkkkkkGkwk.
..kGGGGGGGGGk..
.kGGGGGGGGGGGk.
.kGkkkkkkkkkGk.
.kGGlllllllGGk.
kgGGlllllllGGgk
kggGGlllllGGggk
.kgkggGGGggkgk.
.kkk.kkkkk.kkk."""
OWL = """
..k.......k..
..kkkkkkkkk..
.kwwwBBBwwwk.
.kwywBBBwywk.
.kwkwwowwkwk.
.kcwwwowwwck.
.kBcBcBcBcBk.
kBBwcBwBcwBBk
kbBcwcBcwcBbk
kbBBcwcwcBBbk
.kbBBcwcBBbk.
..kbbBBBbbk..
...kyk.kyk..."""
COG = """
....kk.kk....
.kk.kakak.kk.
.kakkaaakkak.
..kaaaaaaak..
kkkaakkkaakkk
kaaakk.kkaaak
.kaakk.kkaak.
kaaakk.kkaaak
kkkaakkkaakkk
..kaaaaaaak..
.kakkaaakkak.
.kk.kakak.kk.
....kk.kk...."""
def drawn(name, s):
    rows = s.strip("\n").split("\n"); w = max(map(len, rows)); a = np.zeros((len(rows), w, 3), np.uint8); m = np.zeros((len(rows), w), bool)
    for y, r in enumerate(rows):
        for x, c in enumerate(r):
            if INKS.get(c): a[y, x] = INKS[c]; m[y, x] = True
    region(name, a, m)

def board(name, words, w, h=13):
    """A pointing sign, with a few strokes on it for writing. What it says is in HouseText."""
    a = paint(np.clip(.55+(noise(h, w, 3, 16, len(name)*7)-.5)*.5, 0, 1), K.OAK, .7); m = np.ones((h, w), bool)
    for y in range(h): e = abs(y-h//2); m[y, w-1-e if words[0] == ">" else 0: w if words[0] == ">" else 1+e] = False
    x = 5
    for c in words[1:]:
        if c != " ": a[4:h-4, x:x+2] = K.WALNUT[0]; a[4+ord(c) % 3, x:x+3] = K.WALNUT[0]
        x += 4
    a[0] = K.OAK[5]; a[h-1] = K.WALNUT[1]; region(name, a, m)

def ground_cover():
    v = .70+(noise(128, 128, 32, 32, 501)-.5)*.40+(noise(128, 128, 8, 8, 502)-.5)*.14; tex("snowfield", paint(np.clip(v, 0, 1), SN, .6), v*.6, strength=1.1)
    v = .52+(noise(64, 64, 6, 6, 511)-.5)*.50+(noise(64, 64, 2, 3, 512)-.5)*.30; tex("trod", paint(np.clip(v, 0, 1), ramp("7488b4", "8ea4cb", "aabedd", "c6d6ec", "dfeaf6"), .7), v, strength=1.5)
    v = .42+(noise(64, 64, 16, 8, 503)-.5)*.5; tex("ice", paint(np.clip(v, 0, 1), ramp("16284c", "264673", "3f6c9c", "6c9cc0", "a9d0e2", "dcf2fa"), .5), v*.4, emit=.05, strength=.8)
    f = paint(np.clip(.34+(noise(32, 32, 4, 4, 207)-.5)*.5, 0, 1), C.LEAF, .8); lie = 19+(noise(32, 32, 32, 5, 9)[0]*9).astype(int)
    for x in range(32): f[lie[x]-4:lie[x]+3, x] = SN[4]; f[lie[x]+3, x] = SN[2]; f[lie[x]-5, x] = SN[3] if x % 2 else f[lie[x]-5, x]
    tex("fir_snow", f); tex("print", np.full((8, 8, 3), (96, 118, 168), np.uint8))
    b = paint(np.clip(.80+(noise(64, 16, 8, 4, 521)-.5)*.35, 0, 1), ramp("8c8a92", "b4b1b6", "d6d3d2", "efece6", "fbf9f3"), .5); q = random.Random(3)
    for _ in range(16): y, x, l = q.randrange(64), q.randrange(16), q.randrange(3, 8); b[y, [(x+i) % 16 for i in range(l)]] = (46, 40, 46); b[(y+1) % 64, [(x+i) % 16 for i in range(1, l-1)]] = (88, 80, 84)
    tex("birch", b); v = .46+(noise(64, 64, 9, 11, 531)-.5)*.6+(noise(64, 64, 3, 3, 532)-.5)*.3; tex("menhir", paint(np.clip(v, 0, 1), ramp("2a2c3c", "3e4356", "585f76", "767f97", "98a2b6", "bcc5d2"), .6), v, strength=2.0)

def surfaces():
    K.OUT = ART; K.OUT.mkdir(parents=True, exist_ok=True); TEX.clear(); K.R.seed(7); C.everything(); M.festive("HouseWoods")
    ground_cover()
    n = np.zeros((128, 256, 3), float); yy = np.linspace(0, 1, 128)[:, None]; n[:] = np.array([10, 14, 34])*(1-yy[..., None])+np.array([34, 54, 104])*yy[..., None]; q = random.Random(12)
    for _ in range(210): y, x = int(q.random()**1.5*100), q.randrange(256); n[y, x] = np.array([236, 240, 255])*q.choice((.45, .7, 1))
    tex("night", n.astype(np.uint8), emit=1.0); shadow_hand(); tex("goldlit", np.full((8, 8, 3), (255, 206, 104), np.uint8), emit=1.8)
    for nm, s in (("frog", FROG), ("owl", OWL), ("cog_small", COG)): drawn(nm, s)
    board("sign_a", ">abc de", 38); board("sign_b", "<fgh ijk", 42)
    tex("atlas", K.ATLAS, cutout=K.ATLAS_A)

def shadow_hand():
    """A stone needle, laid out flat and a long way: straight sides, and a point. The edge is dithered, because that is what an edge is here."""
    Hh, W = 96, 32; yy, xx = np.mgrid[0:Hh, 0:W]; t = 1-(yy+.5)/Hh; half = np.where(t < .84, .66-.28*t/.84, .38*(1-t)/.16)*W/2; d = half-np.abs(xx-(W-1)/2)
    b = np.tile(K.BAYER, (Hh//4+1, W//4+1))[:Hh, :W]; soft = 1.0+1.6*t; al = np.clip(d/soft+.35, 0, 1) > b*.98+.01; al[:, 0] = al[:, -1] = False
    v = .4+(noise(Hh, W, 8, 4, 541)-.5)*.5; tex("shadowhand", paint(np.clip(v, 0, 1), ramp("1c2850", "222f5e", "2a3a70"), .7), cutout=al)

# ---------------------------------------------------------------- what a wood is made of
def ground():
    def sheet(name, x0, x1, z0, z1, cut):
        g = Group(name); W = TEX["snowfield"]["w"]/PPU; g.quad("snowfield", [(x0, 0, z0), (x1, 0, z0), (x1, 0, z1), (x0, 0, z1)], (0, 1, 0), [(x0/W, z0/W), (x1/W, z0/W), (x1/W, z1/W), (x0/W, z1/W)], cut)
    sheet("floor_kit", -6, 16, -6, 9, .34); sheet("far_kit", -44, 54, 9, 70, 4); sheet("side_kit", -44, -6, -6, 9, 4); sheet("side2_kit", 16, 54, -6, 9, 4)
    s = Group("sky_kit"); s.quad("night", [(-60, -2, 70), (70, -2, 70), (70, 44, 70), (-60, 44, 70)], (0, 0, -1), [(0, 0), (3, 0), (3, 1), (0, 1)])

def fir(name, x, z, s_, solid=False, whole=False):
    g = Group(name, x, z); g.box("wood_dark", 0, 0, 0, .18*s_, .5*s_, .18*s_, grain="y", occ=False)
    for k in range(5):
        y, r, h = (.26+k*.50)*s_, (1.02-k*.18)*s_, .92*s_
        for ax in range(8):
            a0, a1, am = 2*math.pi*(ax-.5)/8, 2*math.pi*(ax+.5)/8, 2*math.pi*ax/8; l = math.hypot(h, r)
            if math.cos(am) < -.3 and not (solid or whole): continue
            g.quad("fir_snow", [(r*math.sin(a0), y, -r*math.cos(a0)), (r*math.sin(a1), y, -r*math.cos(a1)), (r*.14*math.sin(a1), y+h, -r*.14*math.cos(a1)), (r*.14*math.sin(a0), y+h, -r*.14*math.cos(a0))], (math.sin(am)*h/l, r/l, -math.cos(am)*h/l), [(0, 0), (r*.8, 0), (r*.5, 1), (r*.3, 1)], 9)
    if solid: g.solid(0, 0, .95*s_, .8*s_); K.OCC.append((x-.55*s_, 0, z-.55*s_, x+.55*s_, 1.2*s_, z+.55*s_)); K.OWNER.append(name)
    return g

def stick(g, t, p, q, w):
    """A square branch from p to q. Four sides, which is all a branch has at this size."""
    p, q = np.array(p, float), np.array(q, float); d = q-p; l = np.linalg.norm(d); d /= l; a = np.cross(d, (0, 0, 1) if abs(d[2]) < .9 else (0, 1, 0)); a /= np.linalg.norm(a); b = np.cross(d, a); W, Hh = TEX[t]["w"]/PPU, TEX[t]["h"]/PPU
    for n, m in ((a, b), (b, -a), (-a, -b), (-b, a)):
        c = [p+n*w[0]/2-m*w[0]/2, p+n*w[0]/2+m*w[0]/2, q+n*w[1]/2+m*w[1]/2, q+n*w[1]/2-m*w[1]/2]; g.quad(t, [tuple(v) for v in c], tuple(n), [(0, 0), (w[0]/W, 0), (w[0]/W, l/Hh), (0, l/Hh)], 1.2)

def birch(name, x, z, h, seed, lean=.10):
    """Bare, and thin, and very good at shadows."""
    q = random.Random(seed); g = Group(name, x, z); tip = (q.uniform(-lean, lean)*h, h, q.uniform(-lean, lean)*h*.5); stick(g, "birch", (0, 0, 0), tip, (.17, .07))
    for k in range(7):
        t = .34+.60*k/7+q.uniform(-.03, .03); s = 1 if k % 2 else -1; b = [tip[i]*t for i in range(3)]; l = (1.05-.75*t)*q.uniform(.8, 1.25)*h*.34; e = (b[0]+s*l*.80, b[1]+l*.72, b[2]+q.uniform(-.45, .45)*l); stick(g, "birch", b, e, (.065, .03))
        m = [b[i]+(e[i]-b[i])*.55 for i in range(3)]; stick(g, "wood_dark", m, (m[0]+s*l*.12, m[1]+l*.42, m[2]+q.uniform(-.3, .3)*l), (.035, .02)); 
    g.box("snowfield", 0, 0, 0, .40, .07, .32, occ=False); g.solid(0, 0, .22, .22); K.OCC.append((x-.14, 0, z-.14, x+.14, .8, z+.14)); K.OWNER.append(name); return g

def ribbon(name, pts, w, t="trod", y=.012, seed=1):
    """A trodden path along some points, as wide as the feet that made it."""
    q = random.Random(seed); g = Group(name); P = [np.array(p, float) for p in pts]; fine = []
    for a, b in zip(P, P[1:]):
        n = max(1, int(np.linalg.norm(b-a)/.34)); fine += [a+(b-a)*i/n for i in range(n)]
    fine.append(P[-1]); side = []
    for i, p in enumerate(fine):
        d = fine[min(i+1, len(fine)-1)]-fine[max(i-1, 0)]; d /= np.linalg.norm(d); n = np.array((d[1], -d[0])); side.append((p-n*(w/2+q.uniform(-.09, .09)), p+n*(w/2+q.uniform(-.09, .09))))
    for (a, b), (c, d) in zip(side, side[1:]): g.quad(t, [(a[0], y, a[1]), (b[0], y, b[1]), (d[0], y, d[1]), (c[0], y, c[1])], (0, 1, 0), [(v[0]/2, v[1]/2) for v in (a, b, d, c)])
    return g

def boot(g, x, z, ux, uz):
    step(g, x+ux*.055, z+uz*.055, .10+.03*abs(ux), .13-.02*abs(ux)); step(g, x-ux*.085, z-uz*.085, .085, .065)
def step(g, x, z, w, d): g.quad("print", [(x-w/2, .022, z-d/2), (x+w/2, .022, z-d/2), (x+w/2, .022, z+d/2), (x-w/2, .022, z+d/2)], (0, 1, 0), [(0, 0), (1, 0), (1, 1), (0, 1)])
def boots(g, pts, stride=.42):
    """One pair, going somewhere."""
    k = 0
    for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
        l = math.hypot(x1-x0, z1-z0); n = max(1, round(l/stride)); ux, uz = (x1-x0)/l, (z1-z0)/l
        for i in range(n): t = (i+.5)/n; o = .10*(1 if k % 2 else -1); boot(g, x0+(x1-x0)*t+uz*o, z0+(z1-z0)*t-ux*o, ux, uz); k += 1
def paws(g, pts, wander, w, seed):
    """Going the same way, by a much longer route."""
    q = random.Random(seed); T = 0
    for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
        l = math.hypot(x1-x0, z1-z0); n = max(2, round(l/.17)); ux, uz = (x1-x0)/l, (z1-z0)/l
        for i in range(n): t = i/n; o = wander*math.sin(T*2.1+seed)+.035*(1 if i % 2 else -1); step(g, x0+(x1-x0)*t+uz*o, z0+(z1-z0)*t-ux*o, w, w); T += .17

def mound(g, x, z, w, d, h=.10): g.box("snowfield", x, 0, z, w, h, d, occ=False); g.box("snowfield", x+w*.04, h, z, w*.7, h*.6, d*.66, occ=False)
def woodland(seed, keep, n=30, near=()):
    """Trees behind the trees. keep(x, z) says where there is a way through."""
    q = random.Random(seed)
    for k, (x, z, s_) in enumerate(near): fir(f"fir{k}_kit", x, z, s_)
    for k in range(n):
        z = q.uniform(13, 36); x = q.uniform(-10-z*.4, 20+z*.4)
        if keep(x, z): fir(f"wood{k}_kit", x, z, q.uniform(1.5, 2.6))

NIGHT = dict(sky=[.066, .098, .205], equator=[.046, .064, .138], ground=[.044, .058, .112], fog=[.035, .055, .120], fog_from=13, fog_to=44, key=list(MOONLIT))
STYLE = dict(bg=(.03, .045, .10), exposure=.34, contrast=10, saturation=14, bloom=1.15, threshold=.9, vignette=.34, shadow_tint=(.44, .49, .62), light_tint=(.56, .50, .42))

# ---------------------------------------------------------------- the woods
def woods():
    ground(); q = random.Random(31)
    ribbon("path_kit", [(5, -5), (5, .6), (5.5, 2.2), (6.3, 3.2), (6.3, 4.9), (7.3, 5.9), (8.2, 7.2), (8.8, 9.6)], .95, seed=3); ribbon("path2_kit", [(6.2, 5.1), (4.6, 5.5), (3.0, 5.45)], .62, seed=5)
    # the brook, frozen, with one way over it
    g = ribbon("brook_kit", [(-7, 4.9), (-2, 4.5), (1.5, 4.0), (4.6, 3.75), (6.3, 3.95), (8.4, 4.25), (11, 4.0), (17, 4.6)], .86, "ice", .008, 8); mid = lambda x: float(np.interp(x, (-7, -2, 1.5, 4.6, 6.3, 8.4, 11, 17), (4.9, 4.5, 4.0, 3.75, 3.95, 4.25, 4.0, 4.6)))
    g = Group("banks_kit")
    for x in np.arange(-3, 13.4, .30):
        if 5.45 < x < 7.15: continue
        for s in (-1, 1):
            r = q.uniform(.12, .27); zz = mid(x)+s*(.46+q.uniform(-.04, .06)); g.box("menhir" if q.random() < .6 else "stone", x+q.uniform(-.08, .08), 0, zz, r*1.2, r*.7, r, occ=False); g.box("snowfield", x, r*.62, zz, r*1.15, .05, r*.95, occ=False)
    for nm, x0, x1 in (("a", -.4, 2.6), ("b", 2.6, 5.45), ("c", 7.15, 10.4)):          # nobody walks on it, and the dogs know why
        g = Group(f"Brook_{nm}", (x0+x1)/2, mid((x0+x1)/2)); g.quad("ice", [(-.01, .002, -.01), (.01, .002, -.01), (.01, .002, .01), (-.01, .002, .01)], (0, 1, 0), [(0, 0), (.1, 0), (.1, .1), (0, .1)]); g.solid(0, 0, x1-x0, .92)
    g = Group("Bridge", 6.30, 3.95)
    for k in range(9): g.box("oak" if k % 2 else "walnut", 0, .03+.035*math.sin(math.pi*k/8), -.72+.18*k, 1.24, .07, .165, occ=False)
    for sx in (-1, 1):
        for dz in (-.70, 0, .70): g.box("oak", sx*.68, 0, dz, .10, .80, .10, grain="y"); g.box("snowfield", sx*.68, .80, dz, .13, .05, .13, occ=False)
        g.box("oak", sx*.68, .60, 0, .07, .08, 1.50, grain="z"); g.box("snowfield", sx*.68, .68, 0, .09, .035, 1.30, occ=False); g.solid(sx*.70, 0, .16, 1.56)
    g.box("scarlet", .60, .66, -.36, .02, .02, .02, occ=False)
    # trees near enough to have shadows
    for k, (x, z, s_) in enumerate(((.15, 2.9, 1.05), (-.1, 6.6, 1.2), (10.2, 2.7, 1.15), (10.1, 5.7, 1.0), (4.9, 7.3, 1.05), (1.0, 7.5, 1.15), (10.6, 7.6, 1.3))): fir(f"Fir_{k}", x, z, s_, True)
    for k, (x, z, h, sd) in enumerate(((3.55, 2.55, 3.0, 4), (7.65, 2.85, 3.3, 9), (8.95, 5.35, 2.8, 14), (1.75, 3.0, 2.7, 21), (6.55, 6.85, 3.1, 33), (3.45, 6.75, 2.9, 40), (9.35, .9, 2.9, 52))): birch(f"Birch_{k}", x, z, h, sd)
    # a signpost. One of its arms has been turned round, and there is a clean patch in the snow where somebody stood to do it
    g = Group("Signpost", 3.35, 1.35); g.box("oak", 0, 0, 0, .10, 1.55, .10, grain="y"); g.box("snowfield", 0, 1.55, 0, .15, .06, .15, occ=False); art(g, "sign_a", .34, 1.12, -.07, 1.0); art(g, "sign_b", -.36, .72, -.07, 1.0); mound(g, 0, 0, .44, .36, .06); g.solid(0, 0, .2, .2)
    # a log, with somebody on it
    g = Group("Log", 1.30, 1.10); g.box("walnut", 0, .02, 0, 1.55, .30, .32, cut=.5); g.box("oak", -.79, .05, 0, .03, .24, .26, occ=False); g.box("snowfield", .10, .32, .02, 1.25, .05, .26, occ=False); stick(g, "wood_dark", (.45, .25, 0), (.72, .62, -.05), (.10, .05)); g.solid(0, 0, 1.55, .34); art(g, "frog", -.30, .33, -.10, .92)
    # four people made of snow, or two people and two dogs
    g = Group("Snow_family", 8.45, 1.55)
    for x, h, c in ((-.42, 1.0, "gold"), (.12, .92, "wine")): g.box("snowfield", x, 0, 0, .42, h*.46, .36); g.box("snowfield", x, h*.46, 0, .32, h*.30, .28); g.box("snowfield", x, h*.76, 0, .25, h*.24, .23); g.box(c, x, h*.72, -.01, .29, .07, .26, occ=False); g.box("terra", x, h*.86, -.15, .035, .035, .11, occ=False); [g.box("iron", x+s*.06, h*.92, -.12, .03, .035, .02, occ=False) for s in (-1, 1)]
    g.box("wood_dark", -.42, 1.0, 0, .40, .03, .34, occ=False); g.box("wood_dark", -.42, 1.03, 0, .24, .12, .22, occ=False); g.box("iron", .12, .92, 0, .27, .09, .25, occ=False); g.box("iron", .12, .92, -.15, .22, .03, .10, occ=False)
    for x, s_, t in ((.56, .85, "terra"), (-.84, 1.0, "wood_dark")): g.box("snowfield", x, 0, 0, .34*s_, .22*s_, .24*s_); g.box("snowfield", x-.12*s_, .20*s_, -.02, .19*s_, .17*s_, .18*s_); [g.box(t, x-.12*s_+k*.06*s_, .36*s_, 0, .045, .11*s_, .03, occ=False) for k in (-1, 1)]
    g.solid(-.12, 0, 1.75, .38)
    # a fire, and somewhere to sit
    g = Group("Campfire", 2.30, 5.80)
    for k in range(9): t = 2*math.pi*k/9; g.box("menhir", .34*math.cos(t), 0, .28*math.sin(t), .17, .12, .15, occ=False)
    for a in (.3, 1.4, 2.5): stick(g, "wood_dark", (-.24*math.cos(a), .06, -.2*math.sin(a)), (.24*math.cos(a), .15, .2*math.sin(a)), (.09, .08))
    g.box("glow", 0, .06, 0, .20, .10, .16, occ=False); g.solid(0, 0, .74, .62); K.HALOS.append(dict(g="Campfire", x=2.30, y=.42, z=5.75, r=1.5))
    g = Group("Camp_log", 1.25, 5.55); g.box("wood_dark", 0, 0, 0, .34, .27, 1.0, grain="z"); g.box("snowfield", 0, .27, .30, .28, .04, .34, occ=False); g.solid(0, 0, .34, 1.0)
    g = Group("Kettle_kit", 2.95, 6.15); g.box("iron", 0, 0, 0, .24, .20, .22); g.box("iron", 0, .20, 0, .13, .05, .12, occ=False); g.box("iron", .16, .10, 0, .12, .05, .05, occ=False)
    g = Group("cog_kit", 4.35, 5.05); g.flat("cog_small", 0, .03, 0)
    # who has been this way: one pair of boots there and back, and two sets of paws all the way round him
    g = Group("prints_kit"); way = [(4.85, .3), (5.25, 2.1), (6.2, 3.1)]; boots(g, way); boots(g, [(6.35, 4.9), (7.2, 5.75), (8.2, 7.0)]); boots(g, [(8.45, 7.0), (7.45, 5.65), (6.55, 4.85)]); boots(g, [(6.4, 3.05), (5.55, 2.0), (5.15, .3)])
    paws(g, way, .55, .085, 2); paws(g, [(4.6, .3), (5.8, 1.6), (6.1, 3.0)], .75, .070, 7); paws(g, [(6.3, 4.9), (7.6, 5.7), (8.4, 6.9)], .50, .085, 4); paws(g, [(6.1, 5.0), (6.9, 5.9), (8.0, 7.1)], .62, .070, 9)
    m = Group("mounds_kit"); [mound(m, x, z, w, d, h) for x, z, w, d, h in ((.4, 1.9, .9, .6, .12), (9.7, 4.9, .8, .5, .10), (7.6, .5, 1.0, .5, .08), (4.0, 6.9, .7, .5, .09), (2.7, .2, .8, .4, .07))]
    woodland(5, lambda x, z: abs(x-8.8-(z-9)*.10) > 1.7, 32, ((-2.4, 4.6, 1.3), (-1.9, 1.6, 1.2), (-2.6, 8.4, 1.5), (12.3, 1.4, 1.3), (12.0, 4.4, 1.35), (12.9, 7.6, 1.5), (2.8, 9.3, 1.35), (5.4, 9.6, 1.5), (.2, 9.9, 1.5), (7.0, 10.8, 1.4), (11.0, 10.0, 1.5), (3.9, 11.6, 1.7), (-3.0, 11.6, 1.7), (13.4, 11.4, 1.7)))
    return look(**NIGHT, key_power=.34, key_euler=[52, 34, 0], key_shadow=.72, lamps=[lamp("Campfire", 2.30, .55, 5.70, FLAME, 2.4, 4.6, True, "Fire")], **STYLE, strips=[dict(tex="flames", x=2.30, y=.40, z=5.74, w=.62, h=.55, frames=8, fps=9)], sparks=[(2.30, .40, 5.75)]), []

# ---------------------------------------------------------------- the ring
CENTRE, RADIUS = (5.0, 3.35), (2.75, 2.45)                                     # a little wider than it is deep, so that it looks round from where you are
def hour(h, k=1.0): a = 2*math.pi*h/12; return CENTRE[0]+RADIUS[0]*k*math.sin(a), CENTRE[1]+RADIUS[1]*k*math.cos(a)
def ring():
    ground(); q = random.Random(77)
    ribbon("path_kit", [(-6, 2.9), (-.4, 3.1), (1.4, 3.3)], .8, seed=3); ribbon("path2_kit", [(8.7, 3.4), (10.4, 3.2), (16, 3.6)], .8, seed=5)
    g = Group("circle_kit"); n = 40                                              # swept, not long ago, by somebody thorough
    for r0, r1 in ((0, .36), (.36, .72), (.72, 1.0)):
        for k in range(n):
            a, b = 2*math.pi*k/n, 2*math.pi*(k+1)/n; w = lambda r, t: (CENTRE[0]+RADIUS[0]*.90*r*math.sin(t), .010, CENTRE[1]+RADIUS[1]*.90*r*math.cos(t)); P = [w(r0, b), w(r1, b), w(r1, a), w(r0, a)]; g.quad("trod", P, (0, 1, 0), [(p[0]/2, p[2]/2) for p in P])
    for h in range(1, 13):
        x, z = hour(h); front = z < 2.2; tall = {12: 1.75, 1: 1.25, 2: 1.12, 3: 1.30, 4: .74, 5: .46, 6: .40, 7: .48, 8: .70, 9: 1.34, 10: 1.10, 11: 1.20}[h]; w = .50+q.uniform(-.05, .08); g = Group(f"Stone_{h}", x, z)
        g.box("menhir", 0, 0, 0, w, tall*.62, .30, grain="y"); g.box("menhir", q.uniform(-.03, .03), tall*.62, 0, w*.86, tall*.38, .26, grain="y"); g.box("snowfield", 0, tall, 0, w*.92, .07, .29, occ=False); mound(g, 0, -.02, w+.26, .46, .06); g.solid(0, 0, w, .30)
    g = Group("Needle", *CENTRE); g.box("menhir", 0, 0, 0, .52, .20, .44); g.box("menhir", 0, .20, 0, .34, .40, .30, grain="y")
    for y0, y1, w0, w1 in ((.60, 1.35, .27, .20), (1.35, 2.15, .20, .09)): stick(g, "menhir", (0, y0, 0), (0, y1, 0), (w0, w1))
    g.box("snowfield", 0, .20, .10, .46, .04, .18, occ=False); g.solid(0, 0, .46, .40)
    # Its shadow. There is a real one as well, but at this distance a lantern is not much of a sun, and this is the hand of
    # the clock: it has to be the first thing you see. Drawn pointing away from you, one unit long; ShadowHand does the rest.
    g = Group("Shadow_hand", *CENTRE); g.quad("shadowhand", [(-.5, .017, 0), (.5, .017, 0), (.5, .017, 1), (-.5, .017, 1)], (0, 1, 0), [(0, 0), (1, 0), (1, 1), (0, 1)])
    g = Group("door_needle", CENTRE[0], CENTRE[1]-.17); g.box("menhir", 0, .28, 0, .21, .18, .06, occ=False); g.box("gold", 0, .355, -.035, .05, .035, .02, occ=False)       # slides, when it has made its mind up
    for k, (x, z, s_) in enumerate(((.35, 6.1, 1.15), (2.6, 7.3, 1.2), (5.0, 7.75, 1.35), (7.4, 7.3, 1.2), (9.7, 6.0, 1.15), (-.1, 1.0, 1.05), (10.2, .9, 1.1), (9.9, 5.0, .0))):
        if s_: fir(f"Fir_{k}", x, z, s_, True)
    for k, (x, z, h, sd) in enumerate(((1.15, 5.45, 2.9, 4), (8.95, 5.35, 3.1, 14), (3.8, 6.95, 3.0, 33), (6.35, 7.05, 2.8, 41), (.9, .55, 2.7, 52), (9.2, .55, 2.6, 60))): birch(f"Birch_{k}", x, z, h, sd)
    for h, tall in ((4, .74), (10, 1.10), (12, 1.75)):                              # what comes up on a stone when its hour is right
        x, z = hour(h); g = Group(f"Mark_{h}", x, z-.16); y = tall*(.86 if h == 12 else .56); word = {4: "IIII", 10: "X", 12: "XII"}[h]; w = {"I": .070, "X": .15}; u = -sum(w[c] for c in word)/2; hh = .24
        for c in word:
            m = u+w[c]/2; u += w[c]
            for x0, x1 in (((m, m),) if c == "I" else ((m-.055, m+.055), (m+.055, m-.055))): l = math.hypot(x1-x0, hh); nx, ny = -hh/l*.018, (x1-x0)/l*.018; g.quad("goldlit", [(x0-nx, y-hh/2-ny, 0), (x0+nx, y-hh/2+ny, 0), (x1+nx, y+hh/2+ny, 0), (x1-nx, y+hh/2-ny, 0)][::-1], (0, 0, -1), [(0, 0), (1, 0), (1, 1), (0, 1)])
    g = Group("Owl_kit", *hour(11)); art(g, "owl", 0, 1.25, -.02, .95)
    g = Group("prints_kit"); boots(g, [(.2, 3.0), (2.4, 3.2), (4.3, 3.1)]); boots(g, [(4.2, 2.8), (2.4, 2.9), (.2, 2.75)]); ring_ = [(CENTRE[0]+1.45*math.sin(t), CENTRE[1]+1.30*math.cos(t)) for t in np.linspace(-1.4, 5.6, 16)]; boots(g, ring_); paws(g, [(CENTRE[0]+1.9*math.sin(t), CENTRE[1]+1.7*math.cos(t)) for t in np.linspace(-1.2, 11, 30)], .22, .08, 3); boots(g, [(5.6, 3.2), (8.0, 3.35), (10.2, 3.2)])
    m = Group("mounds_kit"); [mound(m, x, z, w, d, h) for x, z, w, d, h in ((1.4, 6.6, .9, .5, .11), (8.6, 6.6, .9, .5, .10), (3.2, .1, .8, .4, .06), (7.3, .05, .9, .4, .06))]
    woodland(8, lambda x, z: True, 34, ((-2.2, 5.0, 1.4), (-2.4, 1.0, 1.3), (-2.0, 7.9, 1.5), (12.2, 5.2, 1.4), (12.4, 1.2, 1.3), (12.0, 7.9, 1.5), (1.3, 9.0, 1.45), (3.8, 9.7, 1.6), (6.3, 9.6, 1.6), (8.8, 9.1, 1.5), (5.1, 11.8, 1.8), (.0, 11.6, 1.8), (10.6, 11.4, 1.8), (-3.4, 11.0, 1.7), (13.9, 11.0, 1.7)))
    # The moon is kept out of it here. There is one shadow worth reading, and it is his.
    return look(**NIGHT, key_power=.26, key_euler=[78, 12, 0], key_shadow=.10, lamps=[lamp("Tower", 10.6, 1.7, 3.4, AMBER, .55, 3.4, mood="Candle")], **STYLE), []

# ---------------------------------------------------------------- the clock
FACE = (5.0, 2.12, 1.86)                                                       # where the middle of it is, and how big
def clock():
    Rooms.GEARS.clear()
    for a in (("brick_shop", None), ("flags_shop", None)): assert a[0] in TEX, a
    C.shell("floor", "brick_shop", "brick_shop", "wood_dark", 1.05, "wood_dark") if "floor" in TEX else C.shell("flags_shop", "brick_shop", "brick_shop", "wood_dark", 1.05, "wood_dark")
    cx, cy, R_ = FACE; n = 48; g = Group("glass_kit")
    y, x = np.mgrid[:64, :64]; d = np.hypot(x-40, y-22)/64; v = np.clip(1.0-d*.72, 0, 1); tex("moonglass", paint(v, ramp("2c4480", "4c6cac", "7898cc", "a4bee0", "cadcee", "eef3f2"), .8), emit=1.0)
    def at(r, t): return cx+r*math.sin(t), cy+r*math.cos(t)
    for r0, r1 in ((0, .5), (.5, 1.0)):
        for k in range(n):
            a, b = 2*math.pi*k/n, 2*math.pi*(k+1)/n; P = [at(R_*r0, a), at(R_*r1, a), at(R_*r1, b), at(R_*r0, b)]; g.quad("moonglass", [(p[0], p[1], 7.30) for p in P], (0, 0, -1), [((p[0]-cx)/R_/2+.5, (p[1]-cy)/R_/2+.5) for p in P])
    g = Group("Rim", 0, 0)
    for r0, r1, z, t in ((R_, R_+.20, 7.12, "wood_dark"), (R_*.965, R_+.02, 7.16, "gold"), (R_*.655, R_*.675, 7.24, "iron")):
        for k in range(n):
            a, b = 2*math.pi*k/n, 2*math.pi*(k+1)/n; P = [at(r0, a), at(r1, a), at(r1, b), at(r0, b)]; g.quad(t, [(p[0], p[1], z) for p in P], (0, 0, -1), [(p[0], p[1]) for p in P])
            if t == "wood_dark": P = [at(R_, a), at(R_, b)]; g.quad(t, [(P[0][0], P[0][1], 7.12), (P[1][0], P[1][1], 7.12), (P[1][0], P[1][1], 7.32), (P[0][0], P[0][1], 7.32)], (-math.sin(a), -math.cos(a), 0), [(0, 0), (.2, 0), (.2, .2), (0, .2)])
    # The numbers, from behind: the wrong way round, and going the wrong way round.
    ROMAN = {1: "I", 2: "II", 3: "III", 4: "IIII", 5: "V", 6: "VI", 7: "VII", 8: "VIII", 9: "IX", 10: "X", 11: "XI", 12: "XII"}
    def stroke(x0, y0, x1, y1, w=.040): dx, dy = x1-x0, y1-y0; l = math.hypot(dx, dy); nx, ny = -dy/l*w/2, dx/l*w/2; g.quad("iron", [(x0+nx, y0+ny, 7.22), (x0-nx, y0-ny, 7.22), (x1-nx, y1-ny, 7.22), (x1+nx, y1+ny, 7.22)], (0, 0, -1), [(0, 0), (.1, 0), (.1, .4), (0, .4)])
    for h, s in ROMAN.items():
        t = -2*math.pi*h/12; px, py = at(R_*.82, t); widths = {"I": .085, "V": .17, "X": .17}; W = sum(widths[c] for c in s); u = W/2; hh = .30                 # laid out right to left
        for c in s:
            m = px+u-widths[c]/2; u -= widths[c]; y0, y1 = py-hh/2, py+hh/2
            if c == "I": stroke(m, y0, m, y1)
            elif c == "V": stroke(m+.06, y1, m, y0, .05); stroke(m-.06, y1, m, y0)
            else: stroke(m-.065, y0, m+.065, y1, .05); stroke(m+.065, y0, m-.065, y1)
    for k in range(60):
        if k % 5: t = 2*math.pi*k/60; a, b = at(R_*.945, t), at(R_*.92, t); stroke(a[0], a[1], b[0], b[1], .016)
    # and the hands, which are for turning, so each is built pointing straight up about the middle of the face
    for nm, l, w in (("Hand_hour", 1.04, .19), ("Hand_minute", 1.50, .13)):
        g = Group(nm, cx, 7.10 if "hour" in nm else 7.05); z = 0; g.quad("iron", [(-w/2, cy-.22, z), (w/2, cy-.22, z), (w*.34, cy+l*.80, z), (-w*.34, cy+l*.80, z)], (0, 0, -1), [(0, 0), (.1, 0), (.1, 1), (0, 1)]); g.quad("iron", [(-w*1.05, cy+l*.78, z), (w*1.05, cy+l*.78, z), (.004, cy+l, z), (-.004, cy+l, z)], (0, 0, -1), [(0, 0), (.1, 0), (.1, .1), (0, .1)]); g.box("iron", 0, cy+l*.42, 0, w*1.9, w*1.1, .015, occ=False)
    g = Group("Boss", cx, 7.0); g.box("gold", 0, cy-.075, 0, .15, .15, .06, occ=False); g.box("iron", 0, cy-.035, -.035, .07, .07, .03, occ=False)
    # the works, either side, all of it stopped
    for a in (("wall_great", .95, 1.62, 6.55, 1.10, 30, "gold", 9), ("wall_second", 2.28, 2.62, 6.70, .56, 18, "copper", -18), ("wall_third", 1.86, 3.50, 6.62, .42, 14, "gold", 24), ("wall_small", 2.52, 1.42, 6.45, .34, 12, "gold", -29),
              ("wall_right", 9.10, 2.35, 6.60, .88, 26, "copper", -11), ("wall_right2", 7.92, 3.25, 6.72, .46, 15, "gold", 21), ("wall_right3", 8.10, 1.20, 6.50, .36, 12, "gold", 27)): Rooms.gear(*a)
    g = Group("Frame", 5, 6.9)
    for x in (-4.95, -2.18, 2.18, 4.95): g.box("wood_dark", x, 0, .20, .20, K.WH-.05, .20, grain="y", cut=.5)
    for sx in (-1, 1): g.box("wood_dark", sx*3.57, .30, .06, 2.7, .14, .16, cut=.5); g.box("wood_dark", sx*3.57, 3.86, .06, 2.7, .14, .16, cut=.5)
    g.solid(-3.55, -.30, 2.95, .95); g.solid(3.55, -.30, 2.95, .95); g.solid(0, .20, 4.3, .20)
    # Up above it all: more tower, and the bell. You see this much of it on a tablet, and at midnight.
    T = TEX["brick_shop"]; tw, th = T["w"]/PPU, T["h"]/PPU; top = 8.4
    for nm, L_, turn, x_, z_ in (("up_back_kit", 11, 0, 5, 7.5), ("up_left_kit", 12, 3, -.5, 1.5), ("up_right_kit", 12, 1, 10.5, 1.5)):
        g = Group(nm, x_, z_, turn); g.quad("brick_shop", [(-L_/2, K.WH, 0), (L_/2, K.WH, 0), (L_/2, top, 0), (-L_/2, top, 0)], (0, 0, -1), [(0, 0), (L_/tw, 0), (L_/tw, (top-K.WH)/th), (0, (top-K.WH)/th)], 1.0)
    g = Group("rafters_kit", 5, 6.9)
    for x in (-4.95, -2.18, 2.18, 4.95): g.box("wood_dark", x, K.WH, .20, .20, top-K.WH, .20, grain="y", cut=1, occ=False)
    g.box("wood_dark", 0, 5.62, -.25, 11, .26, .26, cut=1, occ=False); g.box("wood_dark", 0, 6.9, .1, 11, .22, .22, cut=1, occ=False)
    for sx in (-1, 1): stick(g, "wood_dark", (sx*2.18, 4.55, .05), (sx*1.10, 5.66, -.2), (.14, .14)); g.box("iron", sx*.52, 5.46, -.25, .10, .20, .34, occ=False)
    g = Group("door_bell", 5, 6.62); n = 18; prof = ((5.50, .10), (5.40, .27), (5.26, .335), (4.86, .39), (4.60, .47), (4.44, .60), (4.36, .62))
    for (y1, r1), (y0, r0) in zip(prof, prof[1:]):
        for k in range(n):
            a, b = 2*math.pi*(k-.5)/n, 2*math.pi*(k+.5)/n; m = (a+b)/2; sl = math.hypot(y1-y0, r0-r1); P = [(r0*math.sin(a), y0, -r0*math.cos(a)), (r0*math.sin(b), y0, -r0*math.cos(b)), (r1*math.sin(b), y1, -r1*math.cos(b)), (r1*math.sin(a), y1, -r1*math.cos(a))]
            g.quad("gold" if y0 > 4.4 else "copper", P, (math.sin(m)*(y1-y0)/sl, (r0-r1)/sl, -math.cos(m)*(y1-y0)/sl), [(k/6, y0), (k/6+.1, y0), (k/6+.1, y1), (k/6, y1)])
    g.box("iron", 0, 5.48, 0, .16, .18, .16, occ=False); g.box("iron", 0, 4.24, 0, .15, .16, .15, occ=False)
    g = Group("door_pendulum", 8.55, 6.02); g.box("gold", 0, .92, 0, .045, 2.75, .04, occ=False); g.box("gold", 0, .62, 0, .42, .34, .07); g.box("gold", 0, .55, 0, .30, .48, .06, occ=False)
    g = Group("Weights", 1.55, 5.98); [g.box("iron", dx, .55+dy, 0, .035, 3.1-dy, .035, occ=False) for dx, dy in ((-.24, 0), (.24, .5))]; [g.box("copper", dx, .22+dy, 0, .24, .44, .24, grain="y") for dx, dy in ((-.24, 0), (.24, .5))]
    # where the key goes
    g = Group("Winder", 6.62, 5.70); g.box("wood_dark", 0, 0, 0, .46, .10, .40); g.box("oak", 0, .10, 0, .34, .82, .28, grain="y"); g.box("gold", 0, .56, -.15, .22, .22, .02, occ=False); g.box("iron", 0, .635, -.165, .07, .07, .02, occ=False); g.box("walnut", 0, .92, 0, .42, .06, .36, occ=False); g.solid(0, 0, .46, .40)
    # and what he has been doing up here
    H.armchair("Chair_his", 3.55, 4.55, 0, "wine", None); H.armchair("Chair_yours", 4.85, 4.75, 0, "green", None)
    g = Group("Little_table", 4.20, 4.05); g.box("oak", 0, .42, 0, .44, .05, .38); [g.box("oak", sx*.17, 0, sz*.14, .045, .42, .045, grain="y") for sx in (-1, 1) for sz in (-1, 1)]; H.mug(g, -.11, .47, -.03, "scarlet"); H.mug(g, .11, .47, .06, "cream"); C.candle(g, 0, .47, .12, .12); g.solid(0, 0, .42, .36)
    g = Group("rug_kit", 4.25, 4.2); g.quad("wine", [(-1.6, .012, -1.05), (1.6, .012, -1.05), (1.6, .012, 1.05), (-1.6, .012, 1.05)], (0, 1, 0), [(0, 0), (3.2, 0), (3.2, 2.1), (0, 2.1)], .4); [g.box("gold", 0, .012, sz*1.03, 3.2, .008, .06, occ=False) for sz in (-1, 1)]
    g = Group("Dog_blanket", 5.95, 4.05); g.box("navy", 0, 0, 0, 1.0, .06, .62, occ=False); g.box("cream", .10, .06, .04, .62, .03, .38, occ=False)
    C.crates("Crates", 9.35, 1.0, ((0, 0, 0, .72), (-.10, .66, .02, .44))); g = Group("Books_floor", 2.35, 4.75); y0 = 0
    for w, t in ((.40, "walnut"), (.36, "navy"), (.38, "wine"), (.30, "green")): g.box(t, K.R.uniform(-.03, .03), y0, 0, w, .075, .28); y0 += .075
    g.solid(0, 0, .40, .30); C.lantern(Group("Lantern_L", 0, 0), 3.0, 5.6, 1.35); C.lantern(Group("Lantern_R", 0, 0), 7.35, 5.3, 1.30)
    g = Group("rail_kit"); g.box("oak", 5, .0, -.95, 1.5, .05, .5, occ=False)
    shafts = [C.shaft(cx-1.4, cx+1.4, 1.5, cx-2.2, cx+2.0, 1.2, .16, (.62, .76, 1.0), 6.6)]
    return look([.17, .20, .32], [.19, .18, .25], [.16, .13, .15], [.05, .06, .10], 14, 34, list(MOONLIT), .30, [48, 160, 0], [
        lamp("Face", 5.0, 2.1, 6.2, (.66, .80, 1.0), 2.2, 6.5), lamp("Table", 4.20, .95, 4.0, AMBER, 1.5, 3.2, True, "Candle"), lamp("LanternL", 3.0, 2.75, 5.4, AMBER, 1.1, 3.6, mood="Candle"), lamp("LanternR", 7.35, 2.75, 5.1, AMBER, 1.2, 3.8, mood="Candle"), lamp("Bell", 5.0, 4.75, 5.35, AMBER, 1.1, 2.7, mood="Candle"), lamp("Stairs", 2.6, 2.4, .6, AMBER, 1.3, 5.0), lamp("Stairs2", 8.0, 2.4, 1.4, AMBER, 1.1, 5.0)],
        .5, bg=(.03, .035, .06), exposure=.26, contrast=9, saturation=12, bloom=1.2, threshold=.95, vignette=.32, shadow_tint=(.46, .49, .60), light_tint=(.55, .51, .45), shafts=shafts), []

# ---------------------------------------------------------------- the garden, a week later
def eve():
    """The same garden, from the same script, with the sun taken out and the gate open."""
    M.garden(night=True)
    for g in list(K.GROUPS):
        if g.name in ("Sticks",): K.GROUPS.remove(g)
        if g.name == "Sledge": g.quads = {t: q for t, q in g.quads.items() if not t.startswith("wrap") and t != "scarlet"} | {"scarlet": g.quads["scarlet"][:3*3*2+3*4+99]}
    g = Group("Label_kit", .82, .75); g.box("cream", 0, .19, 0, .16, .02, .11, occ=False)
    lamps = [lamp("Lamppost", 4.1, 2.3, 6.45, AMBER, 2.2, 5.5, mood="Candle"), lamp("Windows", 9.5, 1.8, 3.0, AMBER, 1.8, 5), lamp("Greenhouse", .1, 1.7, 2.6, AMBER, 1.2, 4), lamp("String", 6.9, 2.3, 6.3, AMBER, .9, 4)]
    return look(**NIGHT, key_power=.36, key_euler=[46, -36, 0], key_shadow=.7, lamps=lamps, **STYLE), []

LAMP = """
.....kk.....
....k..k....
....k..k....
...kkkkkk...
..kddddddk..
.kkkkkkkkkk.
.kdyyyyyydk.
.kdywwwwydk.
.kdywwwwydk.
.kdywwwwydk.
.kdyawwaydk.
.kdyaaaaydk.
.kkkkkkkkkk.
.kddddddddk.
..kkkkkkkk.."""
def carried():
    """For Unity to put in Freddie's hand. The light in it is Unity's too."""
    from PIL import Image
    rows = LAMP.strip("\n").split("\n"); g = np.zeros((40, 32, 4), np.uint8)
    for y, r in enumerate(rows):
        for x, c in enumerate(r):
            if INKS.get(c): g[12+y, 10+x] = (*INKS[c], 255)
    Image.fromarray(g).save(ART.parent/"Cast/cast_fx_lantern.png")

ROOMS = dict(eve=eve, woods=woods, ring=ring, clock=clock)
if __name__ == "__main__":
    want = sys.argv[1:] or list(ROOMS); carried(); surfaces()
    for name in want:
        C.begin(); K.R.seed(7); L, P = ROOMS[name](); L["pools"] = list(L["pools"])+P
        if name == "clock": L["spins"] = list(Rooms.GEARS)
        if name == "eve": ground_cover()                                          # it brought its own, and there is only one folder
        print(name, end=": "); K.bake(name, ((1, 0.0),) if name != "clock" else M.WALLS, look=L)
