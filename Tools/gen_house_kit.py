#!/usr/bin/env python3
"""
The house on Christmas morning: every room in the game, joined up.

    upstairs     backstage -- lecture -- workshop
                     |                       |
    downstairs   hall -------- home -------- study
                   |             |
              greenhouse      library ---- gallery (how it was made)
                   |      (behind the bookcase)
                garden (once everything has been found)

Nothing here redraws a room. Each one is the room its own script makes, with
the night taken out of the windows, doors put in the walls and somebody let
loose with the garlands. So when a room changes, this changes with it:

    python3 Tools/gen_house_kit.py            all of them
    python3 Tools/gen_house_kit.py hall       one

They live in their own folders, so nothing a case uses is touched.
"""
import math, random, sys
from pathlib import Path
import numpy as np
from PIL import Image
import case_kit as C
import gen_case_rooms as Rooms
import gen_home_kit as H
import gen_study_kit as K
from case_kit import art, lamp, look, pool, shaft, ramp, paint, noise, tex, region, Group, REG, TEX, PPU

ART = Path(__file__).resolve().parent.parent/"Assets/_Project/Art/Rooms"
AMBER, FLAME, SUN = (1, .72, .38), (1, .54, .22), (1, .93, .80)

# ---------------------------------------------------------------- doors
WAY_W, WAY_H = 32, 66                                                          # one by just over two, at 32 to the unit
def way(name, wall, floor, light, kind="through", far=None):
    """What you see through an open door: a passage, or stairs going up or down."""
    W, Hh = WAY_W, WAY_H; a = np.zeros((Hh, W, 3), np.uint8); yy, xx = np.mgrid[0:Hh, 0:W]; n = noise(Hh+2, W, 3, 3, 700+len(name))[:Hh]
    L = np.array(light, float); mid = (W-1)/2; wall, floor = np.array(wall), np.array(floor)
    if kind == "through":
        x0, x1, y0, y1 = 9, 22, 15, 45                                         # the far wall
        edge = np.minimum(xx/x0, (W-1-xx)/(W-1-x1)).clip(0, 1); ceil = yy < y0*edge; base = Hh-1-(Hh-1-y1)*edge; flo = yy > base
        a[:] = paint(np.clip(.22+.40*edge+(n-.5)*.16, 0, 1), wall, .5); dado = (yy > base-13*(1-.45*edge)) & ~flo; a[dado] = (a[dado]*.70).astype(np.uint8)
        d = np.clip((yy-y1)/(Hh-y1), 0, 1); a[flo] = paint(np.clip(.74-.30*d+(n-.5)*.18, 0, 1), floor, .4)[flo]
        for k in range(-4, 5):                                                 # boards, running away from you
            for y in range(y1+1, Hh):
                x = int(round(mid+(k+.5)*(1.9+5.2*(y-y1)/(Hh-y1))))
                if 0 <= x < W and flo[y, x]: a[y, x] = (a[y, x]*.62).astype(np.uint8)
        a[ceil] = paint(np.clip(.12+(n-.5)*.1, 0, 1), wall, .3)[ceil]
        fw = (xx >= x0) & (xx <= x1) & (yy >= y0) & (yy <= y1); a[fw] = paint(np.clip(.74+(n-.5)*.14, 0, 1), wall, .3)[fw]
        dx0, dx1, dy0 = 12, 19, 22; dd = (xx >= dx0) & (xx <= dx1) & (yy >= dy0) & (yy <= y1); a[dd] = np.clip(L*(1.0-.30*((yy-dy0)/(y1-dy0))[dd])[:, None], 0, 255)
        fr = (xx >= dx0-1) & (xx <= dx1+1) & (yy >= dy0-1) & (yy <= y1) & ~dd; a[fr] = floor[1]
        if far: far(a, dx0, dx1, dy0, y1)
        w = 3.6+3.5*d; glow = flo & (np.abs(xx-mid) < w); k = (.34*(1-d))[glow][:, None]; a[glow] = np.clip(a[glow]*(1-k)+L*k, 0, 255)
    elif kind == "up":
        a[:] = paint(np.clip(.60-.34*(yy/Hh)+(n-.5)*.16, 0, 1), wall, .5); y = Hh-1; carpet = K.WINE; steps = 10
        for k in range(steps):                                                 # a dark riser and a lit tread, ten times, going away
            t = k/(steps-1); rise, tread = max(3, round(5.2-2.4*t)), 2 if t < .7 else 1; ins = round(1+7*t); half = round(7-3.2*t)
            y0 = max(0, y-rise+1); a[y0:y+1, ins:W-ins] = floor[1 if k % 2 else 2]*(.8+.35*t); a[y0:y+1, 16-half:16+half] = carpet[2]*(.85+.4*t); y -= rise
            a[y-tread+1:y+1, ins:W-ins] = np.clip(floor[4].astype(float)*(.92+.28*t), 0, 255); a[y-tread+1:y+1, 16-half:16+half] = np.clip(carpet[4].astype(float)*(.95+.25*t), 0, 255); y -= tread
        land = (yy <= y) & (xx >= 8) & (xx < W-8); g = np.clip((yy/max(1, y)), 0, 1)[..., None]; a[land] = np.clip(L*(.70+.30*g), 0, 255)[land]
        for sx, way_ in ((2, 1), (W-3, -1)):                                   # and a rail going up with them
            for q in range(Hh-6):
                yb = Hh-1-q; x = sx+way_*int(6.2*q/(Hh-6)); yr = yb-16
                if yr >= 0: a[yr:yr+2, x] = floor[1]
                if q % 6 == 0: a[max(0, yr):yb, x] = np.clip(floor[4].astype(float)*.95, 0, 255)
    else:
        a[:] = paint(np.clip(.58-.30*(yy/Hh)+(n-.5)*.16, 0, 1), wall, .5); y = 30; carpet = K.WINE; steps = 9; a[26:30, 1:W-1] = floor[4]; a[26:30, 9:23] = carpet[4]; a[29, 1:W-1] = floor[1]
        for k in range(steps):                                                 # looking down them: every tread lower, narrower and dimmer, and light at the bottom
            t = k/(steps-1); h_ = 5 if k < 2 else 4 if k < 5 else 3; ins = round(1+7.5*t); half = round(7-3*t); dim = 1-.55*math.sin(t*math.pi*.8)
            a[y:y+h_, ins:W-ins] = np.clip(floor[4].astype(float)*dim, 0, 255); a[y:y+h_, 16-half:16+half] = np.clip(carpet[4].astype(float)*dim, 0, 255); a[min(Hh-1, y+h_-1), ins:W-ins] = floor[0]; y += h_
        a[y:, 9:W-9] = np.clip(L, 0, 255); g = (np.clip((yy-50)/16, 0, 1)*(np.abs(xx-mid) < 9))[..., None]*.35; a[:] = np.clip(a*(1-g)+L*g, 0, 255)
        for sx, way_ in ((2, 1), (W-3, -1)):
            for q in range(30, Hh):
                x = sx+way_*int(6.5*(q-30)/36); a[max(0, q-15):max(0, q-13), x] = floor[1]
                if q % 6 == 0: a[q-13:q, x] = np.clip(floor[4].astype(float)*.8, 0, 255)
    a[0] = a[:, 0] = a[:, -1] = (wall[0]*.5).astype(np.uint8); tex(name, a, emit=.80)

def tree_far(a, x0, x1, y0, y1):
    """The library, from outside it: a tree with its lights on."""
    c = (x0+x1)//2
    for r in range(16): w = 1+(r*3)//14+(r % 4 > 1); a[y0+4+r, max(x0, c-w):min(x1+1, c+w+1)] = C.LEAF[2+(r % 3 == 0)]
    for (x, y) in ((0, 3), (-1, 8), (1, 11), (-2, 14), (2, 17), (0, 16)): a[y0+y, min(x1, max(x0, c+x))] = (255, 226, 150)

def garden_far(a, x0, x1, y0, y1):
    for x in range(x0, x1+1): h = 5+(x*7) % 5; a[y1-h:y1+1, x] = C.LEAF[2+x % 3]

def ways():
    way("way_hall", ramp("22263a", "343a54", "4a5070", "646a8c", "8a8eac"), K.STONE, (255, 190, 116))
    way("way_home", H.SAGE, H.HONEY, (255, 216, 150)); way("way_study", K.PAPER, K.WALNUT, (255, 176, 96)); way("way_green", C.PALE, C.PALE, (246, 255, 222), far=garden_far)
    way("way_lecture", C.MIDN, K.WALNUT, (214, 226, 255)); way("way_stage", ramp("1e1218", "38202a", "57303a", "7a4348", "9a5a56"), K.WALNUT, (255, 120, 84)); way("way_shop", K.BRICK, K.STONE, (255, 170, 84))
    way("way_library", H.INKBLUE, H.PALEOAK, (74, 92, 150), far=tree_far); way("way_up", H.MILK, K.OAK, (255, 232, 186), "up"); way("way_down", H.MILK, K.OAK, (255, 206, 140), "down")

TRACK = (7.95, 4.62, 1.78, 1.70)                                               # the middle of it, and how far it goes out each way. LittleTrain has the same
DOORS = []
def door(leads, picture, x, z, turn, frame="walnut", dress=True):
    """
    leads names the room it goes to and is what the scene builder reads. The
    hole in the wall is painted: these walls are one sheet, and it is lit from
    the far side, so it reads as a way out from across the room.
    """
    g = Group(f"way_{leads}_kit", x, z, turn); w, h = WAY_W/PPU, WAY_H/PPU
    g.quad(picture, [(-w/2, .02, -.05), (w/2, .02, -.05), (w/2, h, -.05), (-w/2, h, -.05)], (0, 0, -1), [(0, 0), (1, 0), (1, 1), (0, 1)])
    for sx in (-1, 1): g.box(frame, sx*(w/2+.07), 0, -.07, .15, h+.02, .16, grain="y", occ=False); g.box(frame, sx*(w/2+.07), 0, -.09, .19, .14, .20, occ=False)
    g.box(frame, 0, h, -.07, w+.34, .15, .18, occ=False); g.box(frame, 0, h+.14, -.08, w+.44, .05, .24, occ=False); g.box("stone", 0, 0, -.14, w+.06, .035, .20, occ=False)
    if dress:
        H.garland(g, -w/2-.10, w/2+.10, h+.24, -.12, .05, 2, 7, .13); art(g, "wreath_bow", 0, h-.10, -.20, .50)
    DOORS.append((leads, x, z, turn))
    n = [(0, -1), (-1, 0), (0, 1), (1, 0)][turn] if turn in (0, 2) else ((1, 0) if turn == 3 else (-1, 0))
    s = (0, 1) if n[0] else (1, 0); out = 1.25; hw = w/2-.04; a0 = .16                                        # its light, lying on the floor in front of it
    P = lambda along, away: (x+s[0]*along+n[0]*away, .025, z+s[1]*along+n[1]*away)
    return pool([*P(-hw-.22, a0+out), *P(hw+.22, a0+out), *P(hw, a0), *P(-hw, a0)], .09, 1, 1, (1, .80, .52))

# ---------------------------------------------------------------- the morning
def mix(a, b, t): return [round(x*(1-t)+y*t, 3) for x, y in zip(a, b)]
def morning(L, z=7.44, soft=.75, key=1.05, exposure=None):
    """Takes the night out. The windows look at snow with the sun on it, and everything blue goes gold."""
    g = Group("daylight_kit"); keep = []
    for s in L["strips"]:
        if s["tex"] != "view": keep.append(s); continue
        x0, x1, y0, y1 = s["x"]-s["w"]/2, s["x"]+s["w"]/2, s["y"]-s["h"]/2, s["y"]+s["h"]/2; u = .60 if s["x"] < 5 else .18
        g.quad("morning", [(x0, y0, s["z"]), (x1, y0, s["z"]), (x1, y1, s["z"]), (x0, y1, s["z"])], (0, 0, -1), [(u, .02), (u+s["w"]/8, .02), (u+s["w"]/8, 1), (u, 1)])
    L["strips"] = keep; L["sky"] = mix(L["sky"], [.42, .43, .49], soft); L["equator"] = mix(L["equator"], [.35, .34, .36], soft); L["ground"] = mix(L["ground"], [.27, .23, .21], soft)
    L["fog"] = mix(L["fog"], [.17, .15, .15], soft); L["key"] = [1, .90, .72]; L["keyPower"] = max(L["keyPower"], key); L["bg"] = [.075, .07, .085]
    for l in L["lamps"]:
        c = (l["r"], l["g"], l["b"]); t = 1 if l["mood"] == "Daylight" else .8 if c[2] > c[0] else 0; l["r"], l["g"], l["b"] = mix(c, SUN, t)
        if t == 1: l["power"] = round(l["power"]*.95, 2)
    for s in L["shafts"]+L["pools"]:
        if s["b"] > s["r"]: s["r"], s["g"], s["b"] = 1, .88, .64; s["power"] = round(s["power"]*1.15, 3)
    L["exposure"] = exposure if exposure is not None else L["exposure"]+.02; L["saturation"] = max(4, min(8, L["saturation"])); L["bloom"] = 1.05; L["threshold"] = .92; L["vignette"] = .25; L["shadowTint"] = [.48, .48, .54]; L["lightTint"] = [.55, .51, .45]
    return L

def lights_on(g, spots, t=("bulb", "bauble_red", "bauble_gold", "bulb")):
    for k, (x, y, z) in enumerate(spots): g.box(t[k % len(t)], x, y, z, .055, .055, .055, occ=False)

def hat(g, x, y, z, s=1.0):
    """For anything with a head."""
    g.box("fleece", x, y, z, .34*s, .09*s, .32*s, occ=False); g.box("scarlet", x, y+.08*s, z, .28*s, .14*s, .26*s, occ=False); g.box("scarlet", x+.05*s, y+.21*s, z, .19*s, .11*s, .18*s, occ=False); g.box("scarlet", x+.13*s, y+.30*s, z, .12*s, .07*s, .12*s, occ=False); g.box("fleece", x+.21*s, y+.27*s, z, .10*s, .10*s, .10*s, occ=False)

def presents(name, x, z, items, solid=None, y=0):
    g = Group(name, x, z)
    for (dx, dz, w, h, d, t, r, up) in items: H.gift(g, dx, y+up, dz, w, h, d, t, r)
    if solid: g.solid(*solid)
    return g

# ---------------------------------------------------------------- the rooms
def hall():
    L = Rooms.hall(); P = [door("greenhouse", "way_green", -.42, 2.2, 3, "oak"), door("home", "way_home", 10.42, 2.2, 1, "oak"), door("backstage", "way_up", 4.10, 7.24, 0, "oak")]
    g = Group("garland_kit", 0, 7.02)
    for x0, x1 in ((.1, 3.1), (6.9, 9.9)): H.garland(g, x0, x1, 3.46, .12, .16, 2, 5, .17)
    H.garland(g, 3.4, 6.6, 3.46, .12, .12, 2, 5, .17)
    H.tree("Tree_L", 2.72, 6.72, .42, 5); H.tree("Tree_R", 7.28, 6.72, .42, 5)
    g = Group("Dummy_hat", 3.2, 4.35); hat(g, 0, 1.34, 0, .95)                  # he is on duty
    row = Group("Gifts_in_order", 5, 4.72)                                      # four, identical, dressed by the right
    for k in range(4): H.gift(row, -.66+k*.44, .905, -.02, .30, .24, .30, ("wrap_red", "wrap_navy")[k % 2], ("cream", "gold")[k % 2])
    return L, P
def snowman(g, occ=False, snow="fleece"):
    """In Freddie's other hat. You see him from the greenhouse first, and then you can go out and meet him."""
    g.box(snow, 0, .10, 0, 1.05, .95, .8, occ=occ); g.box(snow, 0, 1.0, 0, .78, .70, .6, occ=occ); g.box(snow, 0, 1.66, 0, .56, .52, .5, occ=occ)
    g.box("scarlet", 0, 1.60, -.04, .66, .13, .6, occ=occ); g.box("scarlet", .22, 1.22, -.34, .14, .42, .06, occ=occ); [g.box("iron", sx*.12, 1.98, -.27, .07, .07, .03, occ=occ) for sx in (-1, 1)]; g.box("terra", 0, 1.86, -.36, .07, .07, .24, occ=occ); [g.box("iron", 0, y, -.33, .07, .07, .03, occ=occ) for y in (1.22, 1.42)]
    g.box("wood_dark", 0, 2.16, 0, .74, .05, .6, occ=occ); g.box("wood_dark", 0, 2.20, 0, .46, .22, .42, occ=occ); [g.box("wood_dark", sx*.72, 1.28, 0, .62, .05, .05, occ=occ) for sx in (-1, 1)]

def garden(night=False):
    """
    Out of the door by the potting shed. The only room without a roof, so it is
    also the only one with something further off than the back wall: a phone held
    upright sees a long way over the fence.
    """
    SN = ramp("5f74a6", "86a0cc", "aec3e4", "cfdff2", "e9f2fb", "ffffff"); q = random.Random(25)
    v = .70+(noise(128, 128, 32, 32, 501)-.5)*.40+(noise(128, 128, 8, 8, 502)-.5)*.14; tex("snowfield", paint(np.clip(v, 0, 1), SN, .6), v*.6, strength=1.1)
    v = .50+(noise(64, 64, 16, 8, 503)-.5)*.5; a = paint(np.clip(v, 0, 1), ramp("38588c", "5c86b8", "8ab4d8", "b8dcee", "e4f6fc"), .5)
    for (x, y, dx, dy, n) in ((8, 20, 1, .45, 22), (30, 29, 1, -.6, 18), (20, 50, 1, .2, 26), (44, 8, .5, 1, 14)):                  # and where somebody has been skating on it
        for k in range(n): a[int(y+dy*k) % 64, int(x+dx*k) % 64] = (236, 250, 255)
    tex("ice", a, emit=.10)
    f = paint(np.clip(.34+(noise(32, 32, 4, 4, 207)-.5)*.5, 0, 1), C.LEAF, .8); lie = 19+(noise(32, 32, 32, 5, 9)[0]*9).astype(int)       # it settles along the bottom of every skirt
    for x in range(32): f[lie[x]-4:lie[x]+3, x] = SN[4]; f[lie[x]+3, x] = SN[2]; f[lie[x]-5, x] = SN[3] if x % 2 else f[lie[x]-5, x]
    tex("fir_snow", f)
    tex("print", np.full((8, 8, 3), SN[1], np.uint8)); w = np.zeros((30, 20, 3), np.uint8); w[:] = paint(np.linspace(.95, .5, 30)[:, None]*np.ones((1, 20)), K.GOLD, .6); w[:, :3] = w[:, -3:] = K.WINE[3]; w[:, 9:11] = K.WALNUT[1]; w[[10, 20]] = K.WALNUT[1]; tex("litwindow", w, emit=1.3)
    def ground(name, x0, x1, z0, z1, cut):
        g = Group(name); W = TEX["snowfield"]["w"]/PPU; g.quad("snowfield", [(x0, 0, z0), (x1, 0, z0), (x1, 0, z1), (x0, 0, z1)], (0, 1, 0), [(x0/W, z0/W), (x1/W, z0/W), (x1/W, z1/W), (x0/W, z1/W)], cut)
    ground("floor_kit", -6, 16, -6, 9, .34); ground("far_kit", -44, 54, 9, 70, 4); ground("side_kit", -44, -6, -6, 9, 4); ground("side2_kit", 16, 54, -6, 9, 4)
    s = Group("sky_kit"); s.quad("night" if night else "morning", [(-60, -2, 70), (70, -2, 70), (70, 30, 70), (-60, 30, 70)], (0, 0, -1), [(0, 0), (3, 0), (3, 1), (0, 1)])

    def fir(name, x, z, s_, solid=False):
        g = Group(name, x, z); g.box("wood_dark", 0, 0, 0, .18*s_, .5*s_, .18*s_, grain="y", occ=False)
        for k in range(5):                                                      # not H.tier, which is cut fine enough to take shadows and there are forty of these
            y, r, h = (.26+k*.50)*s_, (1.02-k*.18)*s_, .92*s_
            for ax in range(8):
                a0, a1, am = 2*math.pi*(ax-.5)/8, 2*math.pi*(ax+.5)/8, 2*math.pi*ax/8; l = math.hypot(h, r)
                if math.cos(am) < -.3 and not solid: continue                     # nobody sees the back of a tree
                g.quad("fir_snow", [(r*math.sin(a0), y, -r*math.cos(a0)), (r*math.sin(a1), y, -r*math.cos(a1)), (r*.14*math.sin(a1), y+h, -r*.14*math.cos(a1)), (r*.14*math.sin(a0), y+h, -r*.14*math.cos(a0))], (math.sin(am)*h/l, r/l, -math.cos(am)*h/l), [(0, 0), (r*.8, 0), (r*.5, 1), (r*.3, 1)], 9)
        if solid: g.solid(0, 0, 1.2*s_, 1.0*s_); K.OCC.append((x-.6*s_, 0, z-.6*s_, x+.6*s_, 1.4*s_, z+.6*s_)); K.OWNER.append(name)
        return g
    for k, (x, z, s_) in enumerate(((-2.6, 9.2, 1.25), (.3, 9.6, 1.0), (2.0, 10.9, 1.35), (7.6, 9.7, 1.15), (9.7, 9.1, 1.4), (12.2, 10.0, 1.2), (8.6, 12.6, 1.5), (.4, 13.4, 1.6), (-3.2, 13.0, 1.5), (13.6, 13.6, 1.6))): fir(f"fir{k}_kit", x, z, s_)
    for k in range(34):
        z = q.uniform(15, 40); x = q.uniform(-12-z*.4, 22+z*.4)
        if abs(x-5-(z-9)*.12) < 2.2: continue
        fir(f"wood{k}_kit", x, z, q.uniform(1.4, 2.4))
    # the fence, and a gate in it that nobody has got round to opening
    g = Group("Fence", 5, 7.42)
    for x in np.arange(-5.5, 5.51, 1.1): g.box("iron", x, 0, 0, .09, 1.02, .09, grain="y"); g.box("snow", x, 1.02, 0, .13, .06, .13, occ=False)
    for y in (.22, .82):
        if night: [g.box("iron", sx*3.12, y, 0, 4.76, .05, .04, occ=False) for sx in (-1, 1)]
        else: g.box("iron", 0, y, 0, 11, .05, .04, occ=False)
    for x in np.arange(-5.3, 5.4, .22):
        if not (night and abs(x) < .74): g.box("iron", x, .10, 0, .03, .82, .03, grain="y", occ=False)
    if night:                                                                  # and a gate that somebody has
        for z in np.arange(.06, .74, .20): g.box("iron", -.70, .06, z, .035, .90, .035, grain="y", occ=False)
        for y in (.14, .84): g.box("iron", -.70, y, .37, .05, .05, .70, occ=False)
    for sx in (-1, 1): g.box("blocks", sx*.90, 0, 0, .34, 1.30, .34, grain="y"); g.box("snow", sx*.90, 1.30, 0, .40, .10, .40, occ=False)
    H.garland(Group("fence_garland_kit", 0, 7.34), .2, 3.9, .94, 0, .10, 3, 5, .13); H.garland(Group("fence_garland2_kit", 0, 7.34), 6.1, 9.9, .94, 0, .10, 3, 5, .13); gw = Group("Gate_wreath", 5-.9*night, 7.34-.12*night); art(gw, "wreath_bow", 0, .42+.24*night, 0, .8-.25*night)

    # the greenhouse, from outside
    g = Group("wall_left", -.5, 1.5, 3); L, SILL, Hh = 12, .92, 3.4; g.box("blocks_pale", 0, 0, .12, L, SILL-.08, .24, cut=.35); g.box("snow", 0, SILL-.08, .06, L, .07, .36, cut=.5, occ=False); bays = 6; bw = L/bays
    for k in range(bays): a_ = -L/2+k*bw; g.quad("glazing", [(a_, SILL, .03), (a_+bw, SILL, .03), (a_+bw, Hh, .03), (a_, Hh, .03)], (0, 0, -1), [(0, 0), (4, 0), (4, 4), (0, 4)])
    for k in range(bays+1): g.box("verd", -L/2+k*bw, SILL, 0, .13, Hh-SILL, .13, grain="y", occ=False)
    g.box("verd", 0, Hh, 0, L, .10, .16, cut=.5, occ=False); g.box("snow", 0, Hh+.10, 0, L, .09, .26, cut=.5, occ=False)
    g = Group("indoors_kit"); g.quad("flags_pale", [(-4.6, .01, -4.5), (-.62, .01, -4.5), (-.62, .01, 7.5), (-4.6, .01, 7.5)], (0, 1, 0), [(0, 0), (1, 0), (1, 3), (0, 3)], .5)
    for (reg, x, z, sc) in (("palm", -1.5, 5.9, 1.3), ("fern", -1.2, 4.6, 1.1), ("orange", -2.3, 4.9, 1.2), ("flowers1", -1.3, 1.0, 1.2), ("fern", -1.5, .2, 1.1), ("palm", -2.6, 2.4, 1.2)): art(g, reg, x, 0, z, sc)
    P = [door("greenhouse", "way_green", -.38, 2.60, 3, "white")]
    # the back of the house, with somebody's lights on
    g = Group("wall_right", 10.5, 1.5, 1); T = TEX["brick"]; g.quad("brick", [(-6, 0, 0), (6, 0, 0), (6, 3.5, 0), (-6, 3.5, 0)], (0, 0, -1), [(0, 0), (12*PPU/T["w"], 0), (12*PPU/T["w"], 3.5*PPU/T["h"]), (0, 3.5*PPU/T["h"])], .35)
    g.box("stone", 0, 0, -.06, 12, .22, .14, cut=.5, occ=False); g.box("snow", 0, 3.5, -.02, 12, .12, .34, cut=.5, occ=False)
    for wx in (-3.7, -.9, 2.4):
        g.quad("litwindow", [(wx-.44, 1.0, -.03), (wx+.44, 1.0, -.03), (wx+.44, 2.36, -.03), (wx-.44, 2.36, -.03)], (0, 0, -1), [(0, 0), (1, 0), (1, 1), (0, 1)])
        for sx in (-1, 1): g.box("white", wx+sx*.50, .94, -.05, .11, 1.50, .12, grain="y", occ=False)
        g.box("white", wx, 2.38, -.06, 1.18, .12, .14, occ=False); g.box("white", wx, .90, -.10, 1.20, .09, .24, occ=False); g.box("snow", wx, .99, -.12, 1.12, .06, .18, occ=False); H.garland(g, wx-.56, wx+.56, 2.50, -.14, .05, 2, 7, .12)

    snowman(Group("Snowman", 2.05, 5.75), True, "snowfield"); K.GROUPS[-1].solid(0, 0, 1.0, .74)
    g = Group("pond_kit", 7.05, 4.75)
    for (w_, d_) in ((2.5, 1.0), (2.1, 1.5), (1.5, 1.8)): g.box("ice", 0, .004, 0, w_, .012, d_, occ=False)
    for k in range(22):
        t = 2*math.pi*k/22; r_ = q.uniform(.14, .26); g.box("stone" if k % 3 else "blocks", 1.32*math.cos(t), 0, .98*math.sin(t), r_, r_*.62, r_*.9); g.box("snow", 1.32*math.cos(t), r_*.60, .98*math.sin(t), r_*.92, .05, r_*.82, occ=False)
    g = C.bench("Bench", 8.85, 6.55, 1.5, "oak", True); g.box("snow", .06, .45, -.02, 1.30, .07, .30, occ=False); g.box("snow", 0, .85, .15, 1.46, .05, .10, occ=False)
    g = Group("Lamppost", 4.10, 6.72); g.box("iron", 0, 0, 0, .26, .12, .26); g.box("iron", 0, .1, 0, .08, 2.1, .08, grain="y"); g.box("glow", 0, 2.24, 0, .20, .28, .20, occ=False); g.box("iron", 0, 2.18, 0, .28, .06, .28, occ=False); g.box("iron", 0, 2.52, 0, .30, .06, .30, occ=False); g.box("snow", 0, 2.58, 0, .28, .08, .28, occ=False); art(g, "wreath_bow", 0, 1.46, -.08, .5); g.solid(0, 0, .24, .24)
    # the kennel, which is for show
    g = Group("Kennel", 9.15, 2.15); g.box("oak", 0, 0, 0, .96, .66, .80); g.box("wood_dark", 0, .03, -.41, .40, .46, .02, occ=False); g.box("oak", 0, .60, -.42, .52, .11, .03, occ=False); [g.box("gold", sx*.12, .63, -.44, .17, .05, .02, occ=False) for sx in (-1, 1)]
    for sx in (-1, 1):
        l_ = math.hypot(.62, .42); g.quad("snowfield", [(sx*.62, .62, -.52), (0, 1.04, -.52), (0, 1.04, .46), (sx*.62, .62, .46)][::(1 if sx < 0 else -1)], (sx*.42/l_, .62/l_, 0), [(0, 0), (.2, 0), (.2, .25), (0, .25)])
    g.quad("oak", [(-.50, .64, -.415), (.50, .64, -.415), (0, .99, -.415), (0, .99, -.415)], (0, 0, -1), [(0, 0), (1, 0), (.5, .4), (.5, .4)]); H.garland(g, -.46, .46, .62, -.46, .04, 2, 6, .08); g.solid(0, 0, .98, .80)
    g = Group("Sledge", .95, .75, 0); [g.box("scarlet", 0, .02, sz*.17, 1.0, .05, .05) for sz in (-1, 1)]; [g.box("oak", 0, .14, dz, .92, .04, .12, occ=False) for dz in (-.14, 0, .14)]; [g.box("scarlet", dx, .05, sz*.17, .05, .10, .05, occ=False) for dx in (-.34, .34) for sz in (-1, 1)]; g.box("scarlet", .50, .05, 0, .05, .16, .38, occ=False); H.gift(g, -.16, .18, 0, .34, .24, .28, "wrap_green", "scarlet"); g.solid(0, 0, 1.0, .40)
    g = Group("Sticks", 1.20, 4.15)                                              # gathered, chewed and gathered again
    for k, (dx, dz, turned) in enumerate(((0, 0, 0), (.05, .13, 0), (-.06, .26, 0), (-.16, .10, 1), (.20, .15, 1), (.02, .08, 0), (-.03, .20, 0))):
        y = (.0, .0, .0, .06, .06, .12, .12)[k]; w_, d_ = (.78-.05*k, .06) if not turned else (.06, .52); g.box("oak" if k % 2 else "walnut", dx, y, dz, w_, .06, d_)
        if k % 3 == 0: g.box("walnut", dx+.18, y+.05, dz+.02, .05, .11, .05, occ=False)
    g.solid(0, .12, .60, .30)
    # lights, strung from the greenhouse to the lamp and on to the house
    for (x0, y0, x1, y1, n, nm) in ((-.4, 3.1, 4.1, 2.5, 15, "a"), (4.1, 2.5, 10.4, 3.2, 21, "b")): lights_on(Group(f"string_{nm}_kit", 0, 6.80), [(x0+(x1-x0)*t, y0+(y1-y0)*t-.62*math.sin(math.pi*t), 0) for t in [k/(n-1) for k in range(n)]])
    g = Group("Tree_lights_kit", 9.7, 9.1); lights_on(g, [((1.25-.44*(k//6))*math.sin(-1.2+.48*(k % 6)), .55+.62*(k//6), -(1.30-.44*(k//6))*math.cos(-1.2+.48*(k % 6))) for k in range(18)])
    # one set of footprints out to the snowman and back, and two smaller sets that went round and round him
    g = Group("prints_kit"); step = lambda x, z, w_, d_: g.quad("print", [(x-w_/2, .014, z-d_/2), (x+w_/2, .014, z-d_/2), (x+w_/2, .014, z+d_/2), (x-w_/2, .014, z+d_/2)], (0, 1, 0), [(0, 0), (1, 0), (1, 1), (0, 1)])
    for (x0, z0, x1, z1) in ((.35, 2.6, 2.0, 4.9), (2.5, 4.9, .55, 2.35)):
        n = 9
        for k in range(n): t = k/(n-1); o = .09*(1 if k % 2 else -1); step(x0+(x1-x0)*t+o, z0+(z1-z0)*t-o*.5, .11, .19)
    for (r0, r1, c, turns, w_) in ((.95, 1.25, (2.05, 5.55), 1.6, .07), (1.15, 1.75, (2.3, 5.1), 1.9, .09)):
        n = int(26*turns)
        for k in range(n):
            t = 2*math.pi*turns*k/n; r_ = r0+(r1-r0)*(k/n)+.10*math.sin(3*t); x, z = c[0]+r_*math.cos(t)+.05*(k % 2), c[1]+r_*.8*math.sin(t)
            if .2 < x < 9.8 and z < 7.1: step(x, z, w_, w_)
    LO = look([.66, .74, .88], [.62, .66, .75], [.56, .60, .68], [.80, .87, .94], 17, 60, [1, .90, .74], 1.05, [40, -40, 0], [
        lamp("Lamppost", 4.1, 2.3, 6.5, AMBER, 1.6, 4, mood="Candle"), lamp("Windows", 9.6, 1.8, 3.0, AMBER, 1.4, 4)], .72, bg=(.78, .86, .93), exposure=-.06, contrast=8, saturation=6, bloom=.75, threshold=1.0, vignette=.16, shadow_tint=(.44, .49, .60), light_tint=(.54, .51, .46), pools=[])
    return LO, P

def greenhouse():
    L = Rooms.greenhouse(); P = [door("hall", "way_hall", 10.40, 2.48, 1, "white")]
    g = Group("garland_kit", 4.55, 4.78); H.garland(g, -.9, .9, .92, -.47, .10, 2, 6, .12); g = Group("Shed_wreath", -.30, 1.75, 3); art(g, "wreath_bow", 0, 1.02, -.12, .8)
    for (n, x, z) in (("Orange_a", 6.35, 6.85), ("Orange_b", 9.9, 7.0)):
        g = Group(f"{n}_lights", x, z-.10); q = random.Random(len(n)*7+int(x)); lights_on(g, [(.34*math.cos(a), 1.35+.34*math.sin(a)+q.uniform(-.1, .1), -.06) for a in [k*.57 for k in range(11)]])
    snowman(Group("snowman_kit", 3.0, 8.75))
    presents("Gifts_tea", 1.62, 2.35, [(-.10, .10, .34, .24, .30, "wrap_green", "gold", 0), (.26, -.04, .26, .32, .26, "wrap_kraft", "scarlet", 0)], (.08, .02, .66, .36))
    L["exposure"] = .06; return L, P
def backstage():
    L = Rooms.backstage(); P = [door("hall", "way_down", -.42, 1.95, 3), door("lecture", "way_lecture", 10.42, 1.50, 1)]
    g = Group("mirror_garland_kit", 3.4, 6.44); H.garland(g, -.72, .72, 2.72, -.02, .10, 1, 7, .15); g = Group("garland_kit", 0, 7.0); H.garland(g, 4.6, 8.9, 3.34, .02, .20, 3, 4.5, .15)
    lights_on(Group("swag_lights_kit", 0, 7.04), [(-.2+k*.30, 3.42-.10*abs(math.sin(k*.52)), -.02) for k in range(16)])
    # The other piece. It is two feet across, painted on both sides and lit from below.
    g = Group("Decoy", 4.60, 4.72); g.box("gold", 0, 1.02, 0, .36, .30, .10, occ=False); g.box("gold", 0, 1.30, 0, .12, .10, .10, occ=False); g.box("gold", .23, 1.12, 0, .12, .12, .10, occ=False); g.box("glow", 0, .93, -.02, .30, .02, .10, occ=False)
    presents("Gift_large", 7.35, .02, [(0, 0, .46, .40, .42, "wrap_gold", "scarlet", .62), (.60, .10, .36, .26, .34, "wrap_red", "cream", .46)])
    L["sky"] = [.27, .24, .30]; L["equator"] = [.25, .20, .24]; L["ground"] = [.19, .14, .14]; L["exposure"] = .66; L["vignette"] = .26; L["bg"] = [.05, .04, .06]
    return L, P
def lecture():
    L = Rooms.lecture(); P = [door("backstage", "way_stage", -.42, 2.12, 3), door("workshop", "way_shop", 10.42, 1.52, 1)]
    g = Group("garland_kit", 5.0, 7.20); H.garland(g, -2.3, 2.3, 3.44, 0, .14, 3, 5.5, .16); g = Group("Bust_hat", 3.62, 6.80); hat(g, 0, 1.40, -.02, .74); H.tree("Tree", 2.62, 6.78, .40, 5)
    for k, (x, z) in enumerate(((1.85, 3.55), (2.95, 1.75), (7.12, 1.75), (8.55, 3.35))): g = Group(f"Gift_seat{k}", x, z); H.gift(g, 0, .77, .02, .26, .18, .24, ("wrap_navy", "wrap_red", "wrap_green", "wrap_gold")[k], ("cream", "cream", "gold", "scarlet")[k])
    return L, P
def workshop():
    L = Rooms.workshop(); P = [door("lecture", "way_lecture", -.42, 2.15, 3, "wood_dark"), door("study", "way_down", 10.42, 3.42, 1, "wood_dark")]
    g = Group("garland_kit", 0, 7.16); H.garland(g, .2, 3.4, 3.30, 0, .16, 2, 5, .15); H.garland(g, 3.7, 6.8, 3.52, 0, .12, 2, 5, .15); g = Group("Bench_garland", 5.0, 5.0); H.garland(g, -2.2, 2.2, .86, -.02, .10, 4, 5, .10)
    g = Group("Safe_wreath", 9.95, 2.35); art(g, "wreath_bow", 0, .12, -.44, .62)
    g = Group("Toy_train", 3.35, 1.55)                                          # finished at about four this morning
    for k, (t, h) in enumerate((("scarlet", .24), ("green", .17), ("gold", .17), ("navy", .17))):
        x = -.45+k*.31; g.box(t, x, .07, 0, .26, h, .19, occ=k == 0); g.box("iron", x, .02, 0, .24, .07, .21, occ=False)
        if k == 0: g.box("iron", x-.07, .31, 0, .06, .12, .06, occ=False); g.box("scarlet", x+.06, .31, 0, .11, .11, .18, occ=False)
        else: g.box(("coals", "wrap_red", "wrap_green")[k-1], x, .07+h, 0, .18, .10, .14, occ=False)
    g.solid(.02, 0, 1.24, .22)
    L["exposure"] = .34; return L, P
def study():
    K.shell(); K.furnish(); P = [door("home", "way_home", -.42, 1.30, 3), door("workshop", "way_up", 7.0, 7.26, 0)]
    g = Group("garland_kit", 9.0, 6.72); H.garland(g, -1.05, 1.05, 1.30, -.06, .09, 3, 6.5, .12); g = Group("Shelf_garland", 4.5, 6.96); H.garland(g, -1.3, 1.4, 3.16, 0, .12, 2, 5, .15)
    presents("Gifts_hearth", 6.12, 6.74, [(-.16, .06, .36, .26, .32, "wrap_navy", "cream", 0), (.22, -.06, .28, .20, .26, "wrap_red", "cream", 0), (-.12, .08, .24, .16, .22, "wrap_gold", "scarlet", .26)], (.02, 0, .72, .42))
    g = Group("Bookstack_hat", .55, 2.55); hat(g, 0, .60, 0, .72)
    strips = [dict(tex="flames", x=9.0, y=.52, z=6.98, w=1.0, h=.875, frames=8, fps=9), dict(tex="view", x=2.0, y=2.145, z=7.44, w=1.5, h=2.25, frames=16, fps=6)]
    L = look([.23, .27, .43], [.19, .19, .28], [.15, .12, .13], [.05, .06, .11], 12, 30, [1, .9, .72], .9, [48, 142, 0], [
        lamp("Fireplace", 9.0, .95, 6.1, (1, .50, .20), 5.6, 8, True, "Fire"), lamp("Window", 2.0, 2.3, 6.3, (.45, .65, 1), 4.6, 7.5, True, "Daylight"), lamp("Desk", 5.72, 2.1, 4.0, (1, .80, .52), 1.8, 5), lamp("Sconces", 7.0, 2.6, 5.7, AMBER, 1.6, 4, mood="Candle"),
        lamp("Sideboard", 9.4, 1.6, 2.0, AMBER, 1.6, 4, mood="Candle"), lamp("Lantern_L", 2.95, 2.75, 4.7, AMBER, 1.0, 3.6, mood="Candle"), lamp("Lantern_R", 7.9, 2.65, 4.7, AMBER, 1.0, 3.6, mood="Candle"), lamp("Front", 4.6, 2.6, -.4, (1, .86, .66), 2.2, 7)],
        .8, exposure=.32, saturation=6, strips=strips, shafts=[shaft(1.3, 2.7, 3.2, 2.4, 4.4, 3.7, .30)], pools=[pool([2.75, .02, 3.4, 4.35, .02, 3.4, 3.35, .02, 6.0, 1.95, .02, 6.0], .13, 3, 4)], sparks=[(9.0, .35, 6.95)])
    return L, P
def home():
    L = H.home(False); P = [door("hall", "way_hall", -.42, 3.05, 3, "white"), door("study", "way_study", 10.42, 3.72, 1, "white")]
    # Behind the bookcase, where it has been the whole time.
    g = Group("way_library_kit", 4.12, 7.44); w, h = WAY_W/PPU*1.12, WAY_H/PPU*1.05; g.quad("way_library", [(-w/2, .02, -.06), (w/2, .02, -.06), (w/2, h, -.06), (-w/2, h, -.06)], (0, 0, -1), [(0, 0), (1, 0), (1, 1), (0, 1)])
    for sx in (-1, 1): g.box("walnut", sx*(w/2+.05), 0, -.05, .11, h, .10, grain="y", occ=False)
    g.box("walnut", 0, h, -.05, w+.22, .11, .10, occ=False); DOORS.append(("library", 4.12, 7.44, 0))
    g = Group("garland_kit", 0, 7.26); H.garland(g, 5.7, 7.6, 3.40, .02, .14, 1, 5, .15); H.garland(g, .5, 3.0, 3.46, -.06, .16, 2, 5, .15)
    presents("Gifts_hearth", 7.42, 5.35, [(-.06, .05, .34, .24, .30, "wrap_red", "cream", 0), (.28, -.05, .24, .30, .24, "wrap_green", "gold", 0)], (.10, 0, .66, .36))
    desk(1.85, 6.98)
    return L, P
def desk(x, z):
    """Under the window from the first of January. Until then the game leaves it out, so it throws no shadow on the room."""
    g = Group("Desk", x, z); b = lambda t, *a, **k: g.box(t, *a, occ=False, **k); w, d, h = 1.36, .52, .74
    b("walnut", 0, h-.05, 0, w, .055, d)
    for s in (-1, 1):
        b("walnut", s*(w/2-.21), .04, .02, .36, h-.09, d-.08, grain="y")
        for k in range(3): b("oak", s*(w/2-.21), .09+k*.205, -d/2+.045, .30, .17, .03); b("gold", s*(w/2-.21), .165+k*.205, -d/2+.02, .06, .025, .03)
    b("wood_dark", 0, h-.17, .02, w-.80, .10, d-.10)
    b("green", -.02, h+.005, -.03, .60, .008, .34)                                                                                       # a blotter
    b("gold", .50, h, .08, .15, .025, .13); b("gold", .50, h+.02, .10, .025, .26, .025); b("green", .50, h+.26, .05, .30, .09, .15); b("bulb", .50, h+.245, .05, .25, .018, .11)
    b("cream", -.50, h, .10, .19, .20, .04); b("scarlet", -.50, h+.155, .078, .19, .055, .012); b("wood_dark", -.50, h+.06, .078, .07, .07, .010)      # the calendar, on a one
    b("wood_dark", .22, h, .15, .06, .06, .06); b("cream", .23, h+.05, .15, .012, .13, .012)                                                # a pen, standing up
    g.solid(0, 0, w, d)
def library():
    L = H.library(); L["exposure"] = .36; L["bloom"] = 1.5                     # it was lit for a camera further off, and nobody walked about in it
    for l in L["lamps"]:
        if l["name"] == "Light_Front": l.update(power=1.7, y=2.6, z=-.2)
        if l["name"] == "Light_Ceiling": l.update(power=3.9)
    # The train on the card is painted on half a track. This one goes round.
    for name in ("track_kit", "Train"): K.GROUPS[:] = [q for q in K.GROUPS if q.name != name]
    gifts = next(q for q in K.GROUPS if q.name == "Gifts"); gifts.x -= .25                                # off the line
    gifts.quads = {t: [([(x-.25, y, z) for x, y, z in P], n, uv) for P, n, uv in quads] for t, quads in gifts.quads.items()}
    g = Group("track_kit", *TRACK[:2])
    for k in range(56): t = 2*math.pi*k/56; g.box("wood_dark", TRACK[2]*math.cos(t), .002, TRACK[3]*math.sin(t), .07, .02, .20 if abs(math.cos(t)) < .7 else .10, occ=False)
    for k, (t, h) in enumerate((("scarlet", .22), ("green", .15), ("gold", .15), ("navy", .15))):
        c = Group(f"Car_{k}", TRACK[0]+.30*k, TRACK[1]-TRACK[3], 0); c.box(t, 0, .06, 0, .24, h, .17, grain="xk", occ=False); c.box("iron", 0, .02, 0, .22, .06, .19, grain="xk", occ=False)
        if k == 0: c.box("iron", -.06, .28, 0, .06, .12, .06, grain="xk", occ=False); c.box("scarlet", .06, .28, 0, .10, .10, .16, grain="xk", occ=False); c.box("bulb", -.13, .14, 0, .02, .05, .05, grain="xk", occ=False)
        else: c.box(("wrap_red", "wrap_kraft", "wrap_green")[k-1], 0, .06+h, 0, .13, .09, .11, grain="xk", occ=False)
    g = Group("mat_kit", 5, -.10); g.box("scarlet", 0, 0, 0, 1.5, .03, .62, occ=False); g.box("cream", 0, .012, 0, 1.30, .022, .46, occ=False); DOORS.append(("home", 5.0, -.45, 2))
    return L, [door("gallery", "way_gallery", 10.42, 1.95, 1, dress=False)]

# ---------------------------------------------------------------- the gallery
CRIMSON = ramp("2a0a12", "46101c", "661826", "862432", "a43a42", "c25a58"); PIX = 48, 30, 144, 90         # one little picture, and the sheet of nine
HUNG = [(3, -.5, 3.95), (3, -.5, 5.85)]+[(0, 1.30+1.85*k, 7.5) for k in range(5)]+[(1, 10.5, 5.85), (1, 10.5, 3.95)]        # clockwise from the door, the way you would go round. GalleryText.Pictures is in the same order
def gallery():
    """
    A long red room with nine pictures in it, each of them half of what a thing
    was and half of what it is. The tenth frame has nothing in it yet.
    """
    C.shell("parquet", "damask", "panelling", "walnut", 1.10, "walnut")
    def hang(k, turn, x, z, w=1.5, h=.9375, y=1.62):
        g = Group(f"Picture_{k}", x, z, turn); f = .11
        for sx in (-1, 1): g.box("gold", sx*(w/2+f/2), y-f, -.07, f, h+2*f, .14, grain="y", occ=False)
        for yy in (y-f, y+h): g.box("gold", 0, yy, -.07, w, f, .14, occ=False)
        for sx in (-1, 1):                                                     # a bit more of it at the corners
            for yy in (y-f, y+h): g.box("brass", sx*(w/2+f/2), yy-.015, -.09, f+.05, f+.03, .16, occ=False)
        if k < 9:
            c, r = k % 3, k//3; u0, u1, v0, v1 = c/3, (c+1)/3, 1-(r+1)/3, 1-r/3
            g.quad("pictures", [(-w/2, y, -.05), (w/2, y, -.05), (w/2, y+h, -.05), (-w/2, y+h, -.05)], (0, 0, -1), [(u0, v0), (u1, v0), (u1, v1), (u0, v1)])
        else: g.box("wood_dark", 0, y, -.02, w, h, .03, occ=False)
        g.box("brass", 0, y+h+.27, -.13, .05, .05, .26, occ=False); g.box("brass", 0, y+h+.25, -.27, .74, .09, .10, occ=False)       # its own light, leaning over it
        if k < 9: g.box("glow", 0, y+h+.225, -.27, .62, .025, .06, occ=False)
        g.box("brass", 0, y-f-.20, -.02, .42, .12, .03, occ=False); g.box("wood_dark", 0, y-f-.165, -.04, .30, .012, .012, occ=False); g.box("wood_dark", 0, y-f-.135, -.04, .22, .012, .012, occ=False)      # and a little plate, too small to read
    for k, (turn, x, z) in enumerate(HUNG): hang(k, turn, x, z)
    hang(9, 1, 10.5, 2.05)
    P = [door("library", "way_library", -.42, 1.95, 3, dress=False)]
    g = Group("runner_kit", 5, 3.05); w, d = 7.2, 3.7; g.quad("runner", [(-w/2, .012, -d/2), (w/2, .012, -d/2), (w/2, .012, d/2), (-w/2, .012, d/2)], (0, 1, 0), [(0, 0), (1, 0), (1, 1), (0, 1)], .25)
    # Somewhere to sit and look at them, all the way round.
    g = Group("Settee", 5, 3.35); T = "green"
    g.box("walnut", 0, 0, 0, 2.30, .10, 1.24); g.box(T, 0, .10, 0, 2.36, .30, 1.30, cut=.4); g.box(T, 0, .40, 0, 1.30, .46, .50); g.box("walnut", 0, .86, 0, 1.34, .05, .54, occ=False); g.box("gold", 0, .10, 0, 2.38, .035, 1.32, occ=False)
    for sx in (-1, 1): g.box("gold", sx*.66, .40, 0, .04, .44, .52, occ=False)
    for k in range(-2, 3): g.box("gold", k*.44, .24, -.655, .035, .035, .012, occ=False)                                                      # buttons
    art(g, "fern", 0, .90, -.02, 1.05); g.box("brass", 0, .90, .0, .34, .16, .30, occ=False); g.solid(0, 0, 2.30, 1.24)
    # Brass posts and a rope, close in under the pictures. He can see over it.
    g = Group("Rope", 0, 6.90); xs = [.80, 2.225, 4.075, 5.925, 7.775, 9.20]
    for x in xs: g.box("brass", x, 0, 0, .22, .04, .22, occ=False); g.box("brass", x, .04, 0, .05, .66, .05, grain="y", occ=False); g.box("brass", x, .70, 0, .10, .08, .10, occ=False)
    for xa, xb in zip(xs, xs[1:]):
        n = 12
        for k in range(n): t = (k+.5)/n; g.box("scarlet", xa+(xb-xa)*t, .66-.20*4*t*(1-t), 0, (xb-xa)/n+.01, .05, .05, occ=False)
    g.solid(5, 0, 8.6, .16)
    for name, x, z in (("Fern_l", .22, 6.92), ("Fern_r", 9.78, 6.92)): g = Group(name, x, z); g.box("walnut", 0, 0, 0, .34, .52, .34, grain="y"); g.box("walnut", 0, .52, 0, .42, .05, .42); art(g, "fern", 0, .56, 0, 1.15); g.solid(0, 0, .40, .40)
    # The visitors' book, by the way out.
    g = Group("Book", 1.10, .62); g.box("walnut", 0, 0, 0, .44, .06, .36); g.box("walnut", 0, .06, 0, .10, .74, .10, grain="y"); g.box("walnut", 0, .80, 0, .66, .06, .48); g.box("wine", 0, .86, 0, .54, .03, .38, occ=False); g.box("cream", 0, .885, 0, .50, .02, .34, occ=False); g.box("wood_dark", 0, .900, 0, .012, .010, .34, occ=False)
    for k in range(2): g.box("wood_dark", -.13, .902, .08-.09*k, .16, .006, .012, occ=False)
    g.box("scarlet", .05, .900, -.20, .03, .010, .10, occ=False); g.solid(0, 0, .52, .38)
    # Daylight, from a skylight nobody can see from down here.
    lit = [pool([x-.95, 1.12, 7.44, x+.95, 1.12, 7.44, x+.34, 2.78, 7.44, x-.34, 2.78, 7.44], .10, 1, 1, (1, .78, .46)) for t, x, z in HUNG if t == 0]
    return look([.34, .30, .36], [.25, .21, .24], [.20, .14, .12], [.05, .035, .05], 16, 42, [1, .90, .76], .85, [56, -18, 0], [
        lamp("Skylight", 5.0, 3.7, 3.1, (1, .92, .80), 4.6, 8.5, True), lamp("Wall_L", 2.2, 2.9, 6.1, (1, .80, .52), 2.6, 4.2), lamp("Wall_M", 5.0, 2.9, 6.1, (1, .80, .52), 2.4, 4.2), lamp("Wall_R", 7.8, 2.9, 6.1, (1, .80, .52), 2.6, 4.2),
        lamp("Side_L", .9, 2.8, 4.9, (1, .80, .52), 2.8, 4.2), lamp("Side_R", 9.1, 2.8, 4.9, (1, .80, .52), 2.8, 4.2), lamp("Empty", 9.3, 2.4, 1.8, (1, .82, .56), 1.4, 3.2), lamp("Front", 5.0, 2.2, -.2, (1, .88, .72), 3.0, 6.5)], .75,
        bg=(.05, .035, .045), exposure=.42, saturation=8, bloom=1.4, threshold=.80, vignette=.28, shadow_tint=(.50, .46, .54), light_tint=(.55, .50, .44), shafts=[shaft(4.0, 6.0, 4.2, 3.1, 6.9, 2.2, .10, (1, .92, .76), 4.6)]), P

WALLS = ((0, -.5), (0, 10.5), (2, 7.5), (1, 0.0))
SETS = dict(HouseCases=dict(hall=hall, greenhouse=greenhouse, backstage=backstage, lecture=lecture, workshop=workshop, garden=garden), HouseStudy=dict(study=study), HouseHome=dict(home=home, library=library), HouseGallery=dict(gallery=gallery))

def festive(own):
    """Whatever this set of surfaces is missing that a garland is made of."""
    yy, xx = np.mgrid[0:32, 0:32]
    if "leaves" not in TEX: v = .5+(noise(32, 32, 4, 4, 206)-.5)*.6; tex("leaves", paint(v, C.LEAF, .8), v, strength=1.4)
    if "needles" not in TEX: v = .24+(noise(32, 32, 4, 2, 407)-.5)*.46+(noise(32, 32, 2, 2, 408)-.5)*.22; tex("needles", paint(np.clip(v, 0, 1), C.LEAF, .8), v, strength=1.4)
    if "bulb" not in TEX: tex("bulb", np.full((8, 8, 3), (255, 226, 168), np.uint8), emit=2.2)
    for n, c in (("bauble_red", (214, 44, 48)), ("bauble_blue", (86, 128, 196)), ("bauble_silver", (222, 228, 238)), ("bauble_gold", (244, 190, 78))):
        if n not in TEX: tex(n, np.full((8, 8, 3), c, np.uint8), emit=.18)
    for n, p, s in (("scarlet", H.SCARLET, 42), ("fleece", H.MILK, 43), ("cream", K.CREAM, 35), ("terra", C.TERRA, 37)):
        if n not in TEX: K.cloth(n, p, s)
    if "white" not in TEX: K.wood("white", H.MILK, 27, .50, .92)
    if "wrap_red" not in TEX:
        for a in (("wrap_red", H.SCARLET, K.CREAM, "star"), ("wrap_green", K.GREEN, K.GOLD, "stripe"), ("wrap_kraft", H.KRAFT, H.SCARLET, "plaid"), ("wrap_navy", K.NAVY, C.SNOW, "star"), ("wrap_gold", K.GOLD, K.CREAM, "stripe")): H.wrap(*a)
    if "wreath_bow" not in REG: H.wreath("wreath_bow", 26, True)
    if "star" not in REG:
        a, m = C.leafy(18, 18); y2, x2 = np.mgrid[0:18, 0:18]; t = np.arctan2(y2-8.5, x2-8.5); r = np.hypot(x2-8.5, y2-8.5); g = r < 4.2+4.2*np.abs(((t+math.pi/2)/(2*math.pi/5)) % 1-.5)*2; a[g] = K.GOLD[4]; a[g & (x2 > 9)] = K.GOLD[3]; m |= g; region("star", a, m)
    if "morning" not in TEX: C.windows()
    ways(); tex("atlas", K.ATLAS, cutout=K.ATLAS_A)

def runner():
    """Dark green, with a gold line round it, so the red has something to be red against."""
    H_, W = 118, 230; yy, xx = np.mgrid[0:H_, 0:W]; n = noise(H_, W, 4, 4, 611); e = np.minimum.reduce([yy, xx, H_-1-yy, W-1-xx]); a = paint(.38+(n-.5)*.24, K.GREEN, .4)
    def put(mask, pal, v): a[mask] = paint(v+(n-.5)*.2, pal, .4)[mask]
    put((e >= 4) & (e < 15), CRIMSON, .52); put((e == 4) | (e == 14), K.GOLD, .55); along = np.where(np.minimum(yy, H_-1-yy) <= np.minimum(xx, W-1-xx), xx, yy); q = np.abs(((along+5) % 14)-7)+np.abs(e-9); put((e > 5) & (e < 14) & (q <= 3), K.GOLD, .60); put((e > 5) & (e < 14) & (q <= 1), K.GREEN, .5)
    put((e > 20) & ((xx//1+yy//1) % 16 == 0) & (((xx-yy) % 16) < 16) & (n > .30), K.GREEN, .66); put((e > 20) & ((xx-yy) % 16 == 0) & (n > .30), K.GREEN, .66); put((e == 19), K.GOLD, .42)
    f = (xx < 3) | (xx > W-4); put(f, K.CREAM, .45); a[f & (yy % 3 == 0)] = K.WINE[0]; tex("runner", a, noise(H_, W, 2, 2, 612)*.5, strength=.7)

def surfaces(own):
    K.OUT = ART/own; K.OUT.mkdir(parents=True, exist_ok=True); TEX.clear(); K.R.seed(7)
    if own == "HouseCases": C.everything()
    elif own == "HouseHome": H.everything(); way("way_gallery", CRIMSON, K.WALNUT, (255, 214, 150))
    elif own == "HouseGallery":
        K.new_atlas(256); C.parquet("parquet", K.OAK, 9); K.wood("walnut", K.WALNUT, 21, .34, .74); K.wood("oak", K.OAK, 23, .40, .80); K.wood("wood_dark", K.WALNUT, 25, .10, .34); K.panelling(); K.stonework(); K.wallpaper("damask", CRIMSON)
        for nm, pal, sd in (("wine", K.WINE, 31), ("green", K.GREEN, 32), ("navy", K.NAVY, 33), ("gold", K.GOLD, 34)): K.cloth(nm, pal, sd)
        K.atlas(); K.solids(); runner(); tex("pictures", np.asarray(Image.open(ART.parent/"Gallery/thumbs.png").convert("RGB")), emit=.42)
    else:
        # The study's own list, from the bottom of its script, in the order it is there.
        K.new_atlas(256); K.floorboards(); K.wood("walnut", K.WALNUT, 21, .34, .74); K.wood("oak", K.OAK, 23, .40, .80); K.wood("wood_dark", K.WALNUT, 25, .10, .34)
        K.panelling(); K.wallpaper(); K.brickwork(); K.stonework(); K.drapes(); K.rug()
        for nm, pal, sd in (("wine", K.WINE, 31), ("green", K.GREEN, 32), ("navy", K.NAVY, 33), ("gold", K.GOLD, 34)): K.cloth(nm, pal, sd)
        K.atlas(); K.view(); K.flames(); K.solids()
    festive(own)

if __name__ == "__main__":
    want = sys.argv[1:]; ways_out = {}
    for own, rooms in SETS.items():
        if want and not set(want) & set(rooms): continue
        surfaces(own)
        for name, make in rooms.items():
            if want and name not in want: continue
            C.begin(); DOORS.clear(); K.R.seed(7); L, P = make()
            if name not in ("greenhouse", "backstage", "home", "library", "garden", "gallery"): L = morning(L)
            L["pools"] = list(L["pools"])+P; K.bake(name, WALLS if name not in ("greenhouse", "garden") else ((1, 0.0),), look=L)
            ways_out[name] = [dict(to=a, x=x, z=z, turn=t) for a, x, z, t in DOORS]
    for k, v in ways_out.items(): print(k, v)
