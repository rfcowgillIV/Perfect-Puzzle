#!/usr/bin/env python3
"""
Everything Ollie and Rufus do besides stand there, and the detective getting
down on one knee to them.

The walk sheets from gen_cast_hd.py stay as they are. Their front and back
rows are sitting poses, which is right for a dog waiting by a fire and wrong
for one crossing a room, so these add a proper trot toward and away from the
camera as well as the gallop, the nap and the rest.

Same cell, same feet, same light as the cast: 32 x 40, standing on row 38.
Each frame is its own file, cast_<who>_<what>_<l|r|f|b><number>.png, and the
left ones are the right ones turned round.

    python3 Tools/gen_dogs_hd.py
"""
import numpy as np
from PIL import Image
from gen_cast_hd import (Canvas, OUT, W, H, STEP, INK, COATW, PATCH, AMBER, TAN, FOX, SKIN, COAT, DARK, SHOE,
                         HAT, HAIR, GOLD, WHITE, RED, lump, tri, fedora)
EYE = (12, 9, 14); TONGUE = [(150, 66, 74), (214, 104, 112), (240, 146, 150)]; MOUTH = (74, 26, 34)

class Layer(Canvas):
    def paste(s, o, dx=0, dy=0, turn=0):
        rgb, a = o.rgb, o.a
        if turn: rgb, a = np.rot90(rgb[4:36], turn).copy(), np.rot90(a[4:36], turn).copy(); rgb = np.pad(rgb, ((4, 4), (0, 0), (0, 0))); a = np.pad(a, ((4, 4), (0, 0)))
        for y, x in zip(*np.nonzero(a)):
            u, v = x+dx, y+dy
            if 0 <= u < W and 0 <= v < H: s.rgb[v, u] = rgb[y, x]; s.a[v, u] = True
        return s
    def leg(s, x0, y0, x1, y1, pal=COATW, w=3, far=False, foot=True):
        """Hip to paw, lit from the left. The far pair are a shade down."""
        n = max(abs(y1-y0), abs(x1-x0), 1); lit, mid, low = (pal[2], pal[1], pal[0]) if far else (pal[3], pal[2], pal[1])
        for k in range(int(n)+1):
            x, y = int(round(x0+(x1-x0)*k/n)), int(round(y0+(y1-y0)*k/n))
            for j in range(w): s.px([(x+j, y)], lit if j == 0 else low if j == w-1 else mid)
        if foot: s.px([(x1+w, y1), (x1+w-1, y1)], low); s.px([(x1+w, y1-1)], mid)

# ---------------------------------------------------------------- heads, drawn where the walk sheet has them
def ollie_side(eyes="open", mouth=0, ears="up"):
    c = Layer()
    if ears == "up":
        c.put(np.hypot((c.xx-16.2-(c.yy-11)*.22)/3.4, (c.yy-11.5)/7.4) < 1, PATCH[1]); c.put(np.hypot((c.xx-15.8-(c.yy-11)*.22)/1.7, (c.yy-11.5)/5.4) < 1, PATCH[2])
        c.put(np.hypot((c.xx-21-(c.yy-11)*.06)/3.6, (c.yy-11.2)/7.6) < 1, PATCH[1]); c.put(np.hypot((c.xx-21.4-(c.yy-11)*.06)/2.4, (c.yy-11.8)/5.8) < 1, AMBER[1]); c.put(np.hypot((c.xx-21.6)/1.6, (c.yy-13)/4.4) < 1, AMBER[2])
    else:                                                                                              # laid back: flat out, or fast asleep
        for (cx, cy, ry, slope, inner) in ((12.6, 14.6, 3.0, .42, False), (14.2, 12.2, 3.3, .62, True)):
            u, v = c.xx-cx, c.yy-cy; q = np.hypot(u, v); a = np.arctan2(slope, 1); p, r = u*np.cos(a)+v*np.sin(a), -u*np.sin(a)+v*np.cos(a)
            c.put(np.hypot(p/7.6, r/ry) < 1, PATCH[1]); c.put(np.hypot((p-.6)/5.4, r/(ry*.62)) < 1, AMBER[1] if inner else PATCH[2])
            if inner: c.put(np.hypot((p-1.6)/3.8, r/(ry*.4)) < 1, AMBER[2])
    lump(c, 21, 18.8, 5.6, 4.8, COATW); lump(c, 21.6, 17.8, 3.0, 2.5, PATCH); lump(c, 18.6, 20.6, 2.0, 1.8, TAN)
    c.rows(20, [(22, 28), (22, 29), (23, 28)], COATW); c.px([(29, 19), (30, 19), (29, 20), (30, 20)], PATCH[0]); c.px([(29, 19)], PATCH[3])
    if mouth: c.row(22, 23, 28, MOUTH); c.row(23, 23, 27, MOUTH); c.row(23, 24, 26, TONGUE[1]); c.rows(24, [(22, 26), (22, 25)], COATW)
    else: c.row(22, 25, 28, PATCH[2])
    if eyes == "open": c.px([(22, 17), (23, 17), (22, 18), (23, 18)], EYE); c.px([(22, 17)], (255, 255, 255)); c.px([(23, 16)], TAN[2])
    else: c.px([(21, 18), (22, 19), (23, 19), (24, 18)] if eyes == "shut" else [(21, 18), (22, 17), (23, 17), (24, 18)], COATW[1]); c.px([(22, 15), (23, 15)], TAN[2])      # light, or it is lost in the patch
    return c

def rufus_side(eyes="open", mouth=0, ears="fold"):
    c = Layer(); lump(c, 21, 18.6, 6.4, 5.6, FOX); c.rows(19, [(24, 28), (23, 30), (22, 30), (23, 29)], COATW); c.px([(29, 18), (30, 18), (30, 19), (29, 19)], PATCH[0]); c.px([(29, 18)], PATCH[3])
    c.px([(25, 22), (24, 20)], FOX[2]); c.px([(24, 14), (25, 15), (25, 16), (26, 17), (25, 14)], COATW[2])
    if mouth: c.row(22, 23, 29, MOUTH); c.row(23, 23, 28, MOUTH); c.row(23, 24, 27, TONGUE[1]); c.rows(24, [(22, 27), (22, 26)], COATW)
    else: c.row(21, 26, 29, PATCH[2])
    if ears == "fold": c.put(tri(c, (15, 12.5), (21.5, 13), (16.5, 21.5)), FOX[1]); c.put(tri(c, (15.6, 12.6), (20.6, 13), (18, 16)), FOX[2]); c.px([(17, 20), (17, 19)], FOX[0])
    else: c.put(tri(c, (19.5, 12.4), (19.5, 17.5), (9.5, 11.5)), FOX[1]); c.put(tri(c, (19, 12.4), (19, 15), (11, 11.6)), FOX[2]); c.px([(10, 12), (11, 12)], FOX[0])
    if eyes == "open": c.px([(23, 16), (24, 16), (23, 17), (24, 17)], (24, 14, 14)); c.px([(23, 16)], (255, 255, 255)); c.row(15, 22, 24, FOX[1])
    else: c.px([(22, 17), (23, 18), (24, 18), (25, 17)] if eyes == "shut" else [(22, 17), (23, 16), (24, 16), (25, 17)], (24, 14, 14))
    return c

def ollie_front(tongue=False, eyes="open"):
    c = Layer()
    for sx in (-1, 1):
        u, v = c.xx-15.5, c.yy-14.0; a_ = u*.80+sx*v*.60; b_ = -sx*u*.60+v*.80; a_ = a_*sx-6.6; b_ = b_+5.2
        c.put(np.hypot(b_/9.4, a_/(4.7-.26*np.clip(-b_, 0, 9))) < 1, PATCH[1])
        c.put((np.hypot(b_/7.6, (a_+.3*sx)/(3.4-.24*np.clip(-b_, 0, 9))) < 1), AMBER[1]); c.put(np.hypot((b_-1.4)/6.2, a_/2.6) < 1, AMBER[2]); c.put(np.hypot((b_-3.4)/4.2, a_/1.9) < 1, AMBER[3])
    lump(c, 15.5, 19.5, 7.6, 5.6, COATW)
    for sx in (-1, 1):
        e = 15.5+sx*3.9; lump(c, e, 18.8, 2.9, 2.6, PATCH); lump(c, 15.5+sx*5.3, 21.6, 1.8, 1.7, TAN); x = 11 if sx < 0 else 19
        if eyes == "open": c.px([(x, 18), (x+1, 18), (x, 19), (x+1, 19), (x, 20), (x+1, 20)], EYE); c.px([(x, 18)], (255, 255, 255)); c.px([(x+1, 20)], (96, 66, 52)); c.px([(x-1 if sx < 0 else x+2, 17)], TAN[2])
        else: c.px([(x-1, 20), (x, 19), (x+1, 19), (x+2, 20)], EYE)
    c.rows(14, [(14, 17), (14, 17), (14, 17), (14, 17), (15, 16), (15, 16)], COATW[1:]+[COATW[3]])
    lump(c, 15.5, 23, 4.2, 2.9, COATW); c.row(21, 14, 17, PATCH[1]); c.row(22, 14, 17, PATCH[0]); c.px([(14, 21), (15, 21)], PATCH[3]); c.px([(15, 23), (16, 23)], PATCH[0]); c.px([(12, 23), (19, 23)], PATCH[2])
    if tongue: c.row(24, 13, 18, MOUTH); c.rows(24, [(15, 17), (15, 17), (15, 17), (15, 16)][:tongue+2], TONGUE)
    else: c.row(24, 13, 18, COATW[0])
    return c

def rufus_front(tongue=False, eyes="open"):
    c = Layer(); lump(c, 15.5, 18.5, 8.2, 6.2, FOX)
    for sx in (-1, 1):
        x0 = 15.5+sx*7.2; c.put(tri(c, (x0-sx*3, 12.5), (x0+sx*4.6, 14.5), (x0+sx*1.8, 21.5)), FOX[1]); c.put(tri(c, (x0-sx*2.4, 12.6), (x0+sx*3.8, 14), (x0+sx*.6, 15.6)), FOX[2 if sx < 0 else 1]); c.px([(int(x0+sx*1.6), 20), (int(x0+sx*2), 19)], FOX[0])
    c.rows(12, [(15, 16), (15, 16), (15, 16), (15, 16), (15, 16), (14, 17), (14, 17), (13, 18), (12, 19)], COATW)
    lump(c, 15.5, 22.4, 5.0, 3.6, COATW); c.row(20, 14, 17, PATCH[1]); c.row(21, 14, 17, PATCH[0]); c.px([(14, 20), (15, 20)], PATCH[3]); c.px([(15, 22), (16, 22)], PATCH[0]); c.px([(12, 22), (19, 21), (18, 24)], FOX[2])
    if tongue: c.row(23, 12, 19, MOUTH); c.row(24, 13, 18, MOUTH); c.rows(24, [(15, 18), (15, 18), (15, 18), (16, 17)][:tongue+2], TONGUE)
    else: c.row(23, 13, 18, COATW[0]); c.row(24, 14, 17, TONGUE[1])
    for x in (11, 19):
        if eyes == "open": c.px([(x, 17), (x+1, 17), (x, 18), (x+1, 18)], (24, 14, 14)); c.px([(x, 17)], (255, 255, 255)); c.row(16, x-1, x+2, FOX[1])
        else: c.px([(x-1, 18), (x, 17), (x+1, 17), (x+2, 18)], (24, 14, 14))
    return c

def ollie_back():
    c = Layer()
    for sx in (-1, 1):
        u, v = c.xx-15.5, c.yy-14.0; a_ = u*.80+sx*v*.60; b_ = -sx*u*.60+v*.80; a_ = a_*sx-6.6; b_ = b_+5.2
        c.put(np.hypot(b_/9.4, a_/(4.7-.26*np.clip(-b_, 0, 9))) < 1, PATCH[1]); c.put(np.hypot(b_/7.0, (a_+.8)/2.6) < 1, PATCH[2])
    lump(c, 15.5, 19.5, 7.4, 5.4, PATCH); c.rows(14, [(14, 17), (14, 17), (14, 17), (13, 18), (13, 18), (12, 19), (12, 19), (11, 20), (11, 20), (10, 21), (11, 20)], COATW); return c

def rufus_back():
    c = Layer(); lump(c, 15.5, 18, 8.2, 6.4, FOX)
    for sx in (-1, 1): x0 = 15.5+sx*7.2; c.put(tri(c, (x0-sx*3, 12.5), (x0+sx*4.6, 14.5), (x0+sx*1.8, 21.5)), FOX[1])
    c.px([(15, 12), (16, 12), (15, 13), (16, 13), (15, 14)], COATW[2]); return c

# ---------------------------------------------------------------- the two of them, by what differs
class Dog:
    def __init__(d, who):
        o = d.o = who == "ollie"; d.who = who; d.side = ollie_side if o else rufus_side; d.front = ollie_front if o else rufus_front; d.back = ollie_back if o else rufus_back
        d.w = 3 if o else 4; d.flat = "back" if o else "fly"
    def tail(d, c, x, y, lift):
        """From the root, up and back. lift 0 hangs, 1 is level, 2 is up."""
        P = {0: ((0, 0), (-1, 1), (-2, 2), (-3, 3), (-4, 3)), 1: ((0, 0), (-1, 0), (-2, -1), (-3, -1), (-4, -2)), 2: ((0, 0), (-1, -1), (-1, -2), (-2, -3), (-2, -4), (-1, -5))}[lift]
        for k, (u, v) in enumerate(P): c.px([(x+u, y+v), (x+u, y+v+1)]+([] if d.o else [(x+u+1, y+v)]), COATW[1 if k == 0 else 3 if k > 2 and not d.o else 2])
    def trunk(d, c, x=0, y=0, long=0, tilt=0.0):
        """Barrel, markings and chest. tilt lowers the front."""
        if d.o: lump(c, 12.5+x, 29.5+y, 8.6+long, 4.8-long*.3, COATW); lump(c, 8.5+x-long*.7, 28.5+y-tilt*.5, 4.4, 3.8, PATCH); lump(c, 18.6+x+long*.6, 26.6+y+tilt, 3.8, 4.8, COATW)
        else: lump(c, 12.5+x, 29+y, 9.4+long, 5.2-long*.3, COATW); lump(c, 13.5+x, 27.2+y+tilt*.3, 5.2+long, 3.4, FOX); lump(c, 6.2+x-long*.7, 28.2+y-tilt*.5, 2.4, 2.2, FOX); lump(c, 19.2+x+long*.6, 26+y+tilt, 3.8, 4.6, COATW)

    def run(d, f):
        c = Layer(); w = d.w
        # hind near, hind far, fore near, fore far: hip and paw; then how high he is, how long, and where the head goes
        L, up, long, hx, hy = (
            (((8, 32, 13, 38), (6, 32, 11, 37), (18, 31, 14, 37), (20, 31, 16, 36)), 1, -.6, 0, 1),
            (((7, 32, 1, 38), (9, 32, 4, 38), (18, 30, 22, 34), (20, 30, 25, 33)), 1, .5, 1, 0),
            (((6, 30, 0, 32), (8, 30, 1, 34), (18, 30, 25, 33), (20, 30, 27, 32)), 3, 1.0, 1, 1),
            (((8, 32, 10, 36), (6, 32, 7, 35), (19, 31, 21, 38), (20, 31, 24, 37)), 1, .1, 0, 2))[f]
        s = Layer(); d.tail(s, 5 if d.o else 4, 27, 1 if f in (1, 2) else 2)
        for i in (1, 3): x0, y0, x1, y1 = L[i]; s.leg(x0, y0, x1, y1, w=w, far=True)
        d.trunk(s, long=long)
        for i in (0, 2): x0, y0, x1, y1 = L[i]; s.leg(x0, y0, x1, y1, w=w)
        s.paste(d.side("open", 1 if f == 2 else 0, d.flat), hx, hy+2)
        return c.paste(s, 0, -up if f == 2 else 0).image()

    def stand(d, lift, eyes="open", mouth=0, hx=0, hy=0, bow=False):
        c = Layer(); w = d.w
        if bow:                                                                                        # elbows on the floor, everything else in the air
            d.tail(c, 5, 25, lift); c.leg(6, 30, 6, 38, w=w, far=True); d.trunk(c, 0, 0, 0, 5.0); c.leg(8, 30, 8, 38, w=w); c.rows(36, [(17, 26), (17, 27), (17, 27)], COATW); c.rows(37, [(20, 28), (20, 29)], COATW)
            return c.paste(d.side(eyes, mouth), hx, 8+hy).image()
        d.tail(c, 5 if d.o else 4, 27, lift); c.leg(7, 32, 7, 38, w=w, far=True); c.leg(17, 32, 17, 38, w=w, far=True); d.trunk(c); c.leg(9 if d.o else 8, 32, 9 if d.o else 8, 38, w=w); c.leg(19, 32, 19, 38, w=w)
        return c.paste(d.side(eyes, mouth), hx, hy).image()

    def petted(d, f):
        """Sat, leaning into it, eyes shut, sweeping the floor."""
        c = Layer(); y = 37; n = 5+f*2
        for k in range(n): c.px([(8-k, y-(k > 3)-(k > 5)-f*(k > 2)), (8-k, y+1-(k > 3)-(k > 5)-f*(k > 2))], COATW[3 if k > 2 else 2])
        lump(c, 11.5, 33, 6.4, 5.8, COATW); lump(c, 9.6, 32.4, 4.6, 4.4, PATCH if d.o else FOX); lump(c, 15.5, 29, 5.0, 6.6, COATW)
        if not d.o: lump(c, 12.6, 27, 3.2, 3.8, FOX)
        c.leg(15, 31, 15, 38, w=d.w, far=True); c.leg(18, 30, 18, 38, w=d.w); c.rows(37, [(8, 14), (8, 15)], COATW)
        return c.paste(d.side("happy", 0, "up" if d.o else "fold"), -2, 1-f).image()

    def nap(d, f):
        c = Layer(); r = f*.55
        if d.o:                                                                                        # a ball with ears
            lump(c, 14.5, 33.2-r*.5, 10.6, 5.6+r, COATW); lump(c, 8.6, 32.2-r, 6.0, 4.6+r, PATCH)
            c.paste(d.side("shut", 0, "back"), -1, 13); c.rows(37, [(6, 19), (5, 20)], COATW); [c.px([(x, 36)], COATW[2]) for x in range(4, 10)]; c.px([(3, 37), (4, 37)], COATW[1])
        else:                                                                                          # flat out, with his legs wherever they fell
            for (x0, x1, y) in ((6, 2, 38), (17, 23, 38)): c.leg(x0, 35, x1, y, w=4)
            lump(c, 12.5, 33.6-r*.5, 10.4, 4.6+r, COATW); lump(c, 11, 31.6-r, 6.6, 3.0+r, FOX); lump(c, 3.6, 33, 2.4, 2.2, FOX); c.px([(1, 36), (0, 37), (1, 37), (2, 35)], COATW[2])
            c.paste(d.side("shut", 0, "fold"), 0, 14)
        return c.image()

    # ------------------------------------------------ what they do with each other
    def sniff(d, f):
        """Neck out, nose working. Two of these face to face is a hello."""
        c = Layer(); w = d.w; d.tail(c, 5 if d.o else 4, 27, 1+f); c.leg(7, 32, 7, 38, w=w, far=True); c.leg(17, 32, 17, 38, w=w, far=True); d.trunk(c, 0, 0, 0, .8); c.leg(9 if d.o else 8, 32, 9 if d.o else 8, 38, w=w); c.leg(19, 32, 19, 38, w=w)
        return c.paste(d.side("open" if f == 0 else "happy", 0, "up" if d.o else "fold"), 1, 3-f).image()

    def lick(d, f):
        c = Layer(); w = d.w; d.tail(c, 5 if d.o else 4, 27, 2 if f else 1); c.leg(7, 32, 7, 38, w=w, far=True); c.leg(17, 32, 17, 38, w=w, far=True); d.trunk(c); c.leg(9 if d.o else 8, 32, 9 if d.o else 8, 38, w=w); c.leg(19, 32, 19, 38, w=w)
        c.paste(d.side("happy", 0, "up" if d.o else "fold"), 0, 1-f*2); y = 21-f*2
        c.px([(28, y+1), (29, y+1), (30, y), (30, y-1)] if f else [(28, y+2), (29, y+2), (29, y+3)], TONGUE[1]); c.px([(30, y-2)] if f else [(28, y+3)], TONGUE[2])
        return c.image()

    def tug(d, f):
        """Every paw braced, sat back on it, teeth shut."""
        c = Layer(); w = d.w; b = f; d.tail(c, 4-b, 29, 2); c.leg(7-b, 33, 11, 38, w=w, far=True); c.leg(17-b, 32, 24, 38, w=w, far=True)
        d.trunk(c, -1-b, 2, .1, .6); c.leg(6-b, 34, 9, 38, w=w); c.leg(18-b, 33, 22, 38, w=w)
        c.paste(d.side("shut" if f else "open", 0, d.flat if f else ("up" if d.o else "fold")), -b, 5); c.row(27, 25-b, 28-b, (244, 240, 232))
        return c.image()

    def snug(d, f):
        """Asleep with his chin on somebody else's back. Nothing under the chin: that is where the somebody goes."""
        c = Layer(); r = f*.55
        lump(c, 12.5, 33.2-r*.5, 9.6, 5.6+r, COATW); lump(c, 7.4, 32.2-r, 5.6, 4.6+r, PATCH if d.o else FOX); lump(c, 17.4, 29.6-r*.4, 4.2, 4.6, COATW)
        c.rows(37, [(5, 17), (4, 18)], COATW); [c.px([(x, 36)], COATW[2]) for x in range(3, 9)]; c.px([(2, 37), (3, 37)], COATW[1])
        return c.paste(d.side("shut", 0, "back" if d.o else "fold"), -1, 7).image()

    def belly(d, f):
        """On his back, all four in the air. The offer is not subtle."""
        c = Layer(); k = 1 if f else -1
        c.px([(x, 38) for x in range(0, 5)]+[(x, 37-f) for x in range(0, 3)], COATW[2]); c.leg(7, 33, 5+k, 26, w=3, far=True, foot=False); c.leg(16, 32, 18-k, 25, w=3, far=True, foot=False)
        lump(c, 12.5, 34.4, 10.2, 4.4, FOX); lump(c, 13, 33, 8.6, 3.4, COATW); lump(c, 12, 33.4, 4.6, 1.8, [TONGUE[2], (250, 206, 198), (255, 224, 214)])
        c.leg(9, 32, 9-k, 25, w=3, foot=False); c.leg(18, 31, 20+k, 25, w=3, foot=False)
        for (x, y) in ((9-k, 24), (20+k, 24), (5+k, 25), (18-k, 24)): c.px([(x, y), (x+1, y), (x+2, y)], COATW[3])
        h = d.side("happy", 1, "fold"); c.paste(h, -1+0, 13)
        return c.image()

    def toward(d, f):
        c = Layer(); st = STEP[f]; b = 1 if st else 0; w = d.w+1
        t = {0: 0, 1: 1, 2: 0, 3: -1}[f]
        for k in range(6): c.px([(20+k//2+t*(k > 2), 29-k), (21+k//2+t*(k > 2), 29-k)], COATW[3 if k > 2 else 2])
        for x in (9, 19): c.leg(x, 32, x, 37, w=3, far=True, foot=False)
        lump(c, 15.5, 29.5+b, 6.2, 5.6, COATW)
        if d.o: lump(c, 20, 29+b, 2.4, 3.4, PATCH)
        else: lump(c, 10.4, 29+b, 2.2, 3.4, FOX); lump(c, 20.6, 29+b, 2.2, 3.4, FOX)
        for s_, x in ((1, 11), (-1, 17)): y = 38 if st != s_ else 36; c.leg(x, 31, x, y, w=w, foot=False); c.row(y, x, x+w-1, COATW[1]); c.px([(x+1, y)], COATW[0])
        return c.paste(d.front(), 0, b).image()

    def away(d, f):
        c = Layer(); st = STEP[f]; b = 1 if st else 0; w = d.w+1
        for x in (12, 17): c.leg(x, 33, x, 37, w=3, far=True, foot=False)
        c.paste(d.back(), 0, b)
        lump(c, 15.5, 30+b, 6.6, 6.0, COATW)
        if d.o: lump(c, 11.6, 29+b, 3.6, 3.8, PATCH)
        else: lump(c, 14, 27.4+b, 5.0, 3.0, FOX); lump(c, 19.6, 31+b, 2.4, 2.4, FOX)
        for s_, x in ((1, 9), (-1, 23-w)): y = 38 if st != s_ else 36; c.leg(x, 32, x, y, w=w, foot=False); c.row(y, x, x+w-1, COATW[1])
        t = {0: 0, 1: 2, 2: 0, 3: -2}[f]
        for k in range(8): x = 15+round(t*k/7); c.px([(x, 30+b-k), (x+1, 30+b-k)], COATW[3]); c.px([(x+2, 30+b-k)], COATW[0]); c.px([(x-1, 30+b-k)], COATW[1]) if k < 5 else None
        return c.image()

    def panting(d, f):
        from gen_cast_hd import ollie, rufus
        c = Layer(); im = np.array((ollie if d.o else rufus)("down", 0)); c.rgb = im[..., :3].copy(); c.a = im[..., 3] > 0
        keep = c.a.copy(); keep[:25] = False; c.a = keep
        return c.paste(d.front(tongue=1+f), 0, f).image()

def kneel(f, who="detective"):
    """Down on one knee with a hand out. Facing right. Both of them do it."""
    import gen_cast_hd as Cast
    COAT, DARK, SHOE = (Cast.ROSE, Cast.JEAN, [Cast.SNEAK[0], Cast.SNEAK[1], Cast.WHITE[2]]) if who == "partner" else (Cast.COAT, Cast.DARK, Cast.SHOE)
    c = Layer(); d = 9; y = 18+d
    c.rows(35, [(8, 15), (7, 15)], [DARK[0], DARK[1], DARK[2], DARK[3]]); c.rows(37, [(5, 11), (5, 10)], SHOE)                   # the knee that is down, and its shoe
    c.rows(31, [(14, 21), (15, 22), (17, 22), (18, 22), (18, 22), (18, 22)], [DARK[0], DARK[1], DARK[2], DARK[3]]); c.row(37, 18, 24, SHOE[1]); c.row(38, 18, 24, SHOE[0]); c.px([(22, 37)], SHOE[2])
    c.rows(y, [(12, 20), (11, 21), (11, 21), (11, 21), (10, 21), (10, 20), (9, 19), (8, 18), (7, 17)], COAT)
    if who == "partner":
        for k in range(7): c.px([(16+(k//2 % 2)-k//5, y+1+k)], COAT[4]); c.px([(17-(k//2 % 2)-k//5, y+1+k)], COAT[1])
        c.row(y+7, 8, 18, COAT[1]); c.row(y+8, 7, 17, COAT[0]); c.row(y, 13, 19, WHITE[1])
    else:
        c.row(y+5, 10, 20, HAT[1]); c.row(y+6, 9, 19, HAT[0]); c.px([(20, y+5)], GOLD[2])
        c.px([(17, y), (18, y), (18, y+1), (19, y+1)], WHITE[2]); c.px([(19, y+2)], RED[2])
    # Over a head, back and forth; then lower down, for a belly or somebody asleep. The elbow keeps his arm out of his own face.
    ax, ay = ((29, y-7), (31, y-9), (28, y+7), (30, y+6))[f]; ex, ey = (23, y+1) if f < 2 else (21, y+4); path = []
    for (x0, y0, x1, y1) in ((15, y+2, ex, ey), (ex, ey, ax, ay)):
        n = max(abs(x1-x0), abs(y1-y0)); path += [(int(round(x0+(x1-x0)*k/n)), int(round(y0+(y1-y0)*k/n))) for k in range(n+1)]
    for k, (x, v) in enumerate(path):
        hand = k >= len(path)-4; pal = SKIN if hand else COAT; c.px([(x, v)], pal[3]); c.px([(x, v+1), (x+1, v+1)], pal[2]); c.px([(x, v+2)], pal[1])
        if k == len(path)-5: c.px([(x, v), (x, v+1), (x, v+2), (x+1, v+1)], COAT[1])
    # his head and hat, exactly as he wears them standing
    im = np.array(getattr(Cast, who)("right", 0)); h = Layer(); h.rgb = im[..., :3].copy(); h.a = im[..., 3] > 0; h.a[18:] = False
    return c.paste(h, 1, d).image()

def puff(f):
    c = Layer()
    for (x, y, r) in (((13, 34, 3.2), (18, 35, 2.6)), ((11, 32, 2.8), (16, 30, 2.2), (20, 33, 2.4)), ((9, 29, 1.6), (17, 26, 1.4), (22, 30, 1.6)))[f]: lump(c, x, y, r, r, [(150, 126, 104), (186, 160, 134), (214, 190, 164)])
    return Image.fromarray(np.dstack([c.rgb, c.a.astype(np.uint8)*255]))

def heart():
    c = Layer(); R = [(150, 30, 52), (214, 52, 74), (242, 96, 108), (255, 178, 176)]
    c.rows(16, [(12, 14), (11, 15), (11, 20), (11, 20), (12, 19), (13, 18), (14, 17), (15, 16)], [R[1]]*4); c.row(16, 17, 19, R[1]); c.row(17, 16, 20, R[1]); c.px([(12, 17), (13, 17), (12, 18)], R[3]); c.px([(13, 18), (14, 17)], R[2])
    c.px([(20, 18), (20, 19), (19, 20), (18, 21), (17, 22), (16, 23)], R[0]); return c.image()

def rope(f):
    """The rope toy: a knot at each end and a good deal of history."""
    c = Layer(); R = [(134, 40, 46), (206, 70, 66), (238, 122, 104)]; B = [(66, 92, 128), (120, 156, 190), (176, 206, 226)]
    for x in range(7, 26):
        y = 24+(1 if f and 12 < x < 20 else 0); p = R if (x+f) % 6 < 3 else B; c.px([(x, y)], p[2]); c.px([(x, y+1)], p[1]); c.px([(x, y+2)], p[0])
    for x in (5, 24): c.rows(23, [(x+1, x+2), (x, x+3), (x, x+3), (x, x+3), (x+1, x+2)], [(150, 128, 98), (196, 172, 136), (226, 206, 172), (246, 232, 206)])
    for x, y in ((3, 24), (3, 26), (4, 25), (29, 24), (29, 26), (28, 25)): c.px([(x, y)], (226, 206, 172))
    return c.image()

def zed():
    c = Layer(); Z = (222, 232, 255); c.row(16, 13, 18, Z); c.px([(17, 17), (16, 18), (15, 19), (14, 20)], Z); c.px([(18, 17), (17, 18), (16, 19), (15, 20)], (170, 184, 226)); c.row(21, 13, 18, Z); return c.image()

if __name__ == "__main__":
    sheet = []
    def save(who, what, im, both=True):
        im.save(OUT/f"cast_{who}_{what}.png") if not both else None
        if both:
            name, n = what[:-1], what[-1]; im.save(OUT/f"cast_{who}_{name}_r{n}.png"); im.transpose(Image.FLIP_LEFT_RIGHT).save(OUT/f"cast_{who}_{name}_l{n}.png")
        sheet.append(im)
    for who in ("ollie", "rufus"):
        d = Dog(who)
        for f in range(4): save(who, f"run{f}", d.run(f))
        save(who, "wag0", d.stand(1)); save(who, "wag1", d.stand(2))
        save(who, "bark0", d.stand(2, mouth=0, hy=1)); save(who, "bark1", d.stand(2, "open", 1, -1, -2))
        save(who, "bow0", d.stand(1, bow=True)); save(who, "bow1", d.stand(2, bow=True))
        for f in range(2): save(who, f"petted{f}", d.petted(f)); save(who, f"nap{f}", d.nap(f)); save(who, f"pant_f{f}", d.panting(f), False)
        for f in range(4): save(who, f"trot_f{f}", d.toward(f), False); save(who, f"trot_b{f}", d.away(f), False)
        if who == "rufus": [save(who, f"belly{f}", d.belly(f)) for f in range(2)]
        for f in range(2): save(who, f"sniff{f}", d.sniff(f)); save(who, f"lick{f}", d.lick(f)); save(who, f"tug{f}", d.tug(f)); save(who, f"snug{f}", d.snug(f))
    for who in ("detective", "partner"):
        for f in range(2): save(who, f"kneel{f}", kneel(f, who)); save(who, f"kneel_low{f}", kneel(2+f, who))
    for f in range(3): puff(f).save(OUT/f"cast_fx_puff_{f}.png"); sheet.append(puff(f))
    for f in range(2): rope(f).save(OUT/f"cast_fx_rope_{f}.png"); sheet.append(rope(f))
    heart().save(OUT/"cast_fx_heart.png"); zed().save(OUT/"cast_fx_zed.png"); sheet += [heart(), zed()]
    cols = 11; b = Image.new("RGBA", (W*cols, H*((len(sheet)+cols-1)//cols)), (92, 64, 44, 255))
    for i, im in enumerate(sheet): b.alpha_composite(im, (i % cols*W, i//cols*H))
    b.resize((b.width*4, b.height*4), 0).save("/tmp/dogs_hd.png"); print(len(sheet), "drawings")
