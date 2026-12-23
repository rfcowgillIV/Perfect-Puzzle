#!/usr/bin/env python3
"""
The rooms of Cases 2 to 6.

Each one keeps the argument its first version made:

    hall         rules        the only room that is symmetrical, about x = 5
    greenhouse   clues        the only daylit one, and somewhere to breathe
    backstage    misdirection nothing lines up, and the glamour is elsewhere
    workshop     the curve    everything in it only works in an order
    lecture      the aha      cold and clear, with one candle outnumbered

Lamps, weather and finish are written into the kit beside the geometry, so
Unity and the browser preview light the same room the same way.

    python3 Tools/gen_case_rooms.py            all five
    python3 Tools/gen_case_rooms.py hall       one
"""
import math, random, sys
import case_kit as C
from case_kit import (K, Group, R, REG, PPU, art, table, bench, stool, crates, candle, lantern, posts, window, shell, shaft, pool, lamp, look)

WALLS = ((0, -.5), (0, 10.5), (2, 7.5), (1, 0.0))
AMBER, FLAME, MOONLIT = (1, .72, .38), (1, .54, .22), (.52, .68, 1)

# ---------------------------------------------------------------- Case 2
def hall():
    shell("flags_hall", "blocks", "blocks", "stone", .9, "stone"); strips = []
    g = Group("court_kit", 5, 2.35); w, d = 6.0, 3.5; g.quad("court", [(-w/2, .012, -d/2), (w/2, .012, -d/2), (w/2, .012, d/2), (-w/2, .012, d/2)], (0, 1, 0), [(0, 0), (1, 0), (1, 1), (0, 1)], .3)
    g = Group("piers_kit")
    for x in (-.32, 1.12, 3.28, 6.72, 8.88, 10.32): g.box("blocks", x, 0, 7.36, .36, K.WH-.1, .28, cut=.4, occ=False); g.box("stone", x, 0, 7.32, .46, .30, .38, occ=False); g.box("stone", x, 3.20, 7.32, .46, .14, .38, occ=False)
    g.box("stone", 5, 3.34, 7.33, 11, .12, .34, cut=.5, occ=False)
    for x in (2.2, 7.8):
        g = Group(f"HighWindow_{'L' if x < 5 else 'R'}", x, 0); window(g, 0, 1.22, 1.24, 1.86, strips, "stone", cols=2, rows=3); strips[-1]["x"] = x
    # orders for the day, and the rule beside them. A pair, naturally.
    g = Group("Orders", 6.0, 7.42); art(g, "orders", 0, .94, 0, .94, "oak")
    g = Group("Crest", 5.0, 7.40); art(g, "crest", 0, 2.02, -.02, 1.0); g.box("brass", 0, 1.94, .02, .7, .05, .06, occ=False)
    g = Group("Banners", 0, 7.12)
    for x in (.40, 9.60, 3.28, 6.72): art(g, "banner", x, 1.42 if x in (3.28, 6.72) else 1.30, 0, 1.0); g.box("brass", x, 3.18 if x in (3.28, 6.72) else 3.06, .02, .84, .05, .05, occ=False)
    for side, sx, turn in (("L", -.18, 3), ("R", 10.18, 1)):                                    # measuring rods, racked like pikes
        g = Group(f"Rack_{side}", sx, 4.4, turn); g.box("oak", 0, .12, 0, 2.0, .10, .34); g.box("oak", 0, 1.30, .08, 2.0, .10, .12); g.solid(0, 0, 2.0, .34)
        for q in (-.95, .95): g.box("oak", q, 0, .02, .10, 1.50, .16, grain="y")
        for k in range(7): x = -.72+k*.24; g.box("cream", x, .22, -.02, .05, 1.72, .05, grain="y"); [g.box("iron", x, .40+j*.28, -.05, .055, .025, .02, occ=False) for j in range(5)]; g.box("brass", x, 1.94, -.02, .07, .10, .07)
    for side, x in (("L", 1.0), ("R", 9.0)):
        g = Group(f"Brazier_{side}", x, 6.35)
        for a in range(3): g.box("iron", .20*math.cos(a*2.09+.5), 0, .20*math.sin(a*2.09+.5), .06, .62, .06)
        g.box("iron", 0, .52, 0, .30, .08, .30); g.box("iron", 0, .60, 0, .62, .16, .62); g.box("coals", 0, .74, 0, .50, .06, .50, occ=False); g.solid(0, 0, .60, .60); K.HALOS.append(dict(g="", x=x, y=.98, z=6.25, r=1.05))
        strips.append(dict(tex="flames", x=x, y=1.02, z=6.28, w=.62, h=.58, frames=8, fps=9))
        g = Group(f"Lectern_{side}", x-(-.7 if x < 5 else .7), 5.30); g.box("stone", 0, 0, 0, .52, .10, .46); g.box("oak", 0, .10, 0, .22, .74, .20, grain="y"); g.box("oak", 0, .84, -.02, .66, .08, .50); g.box("oak", 0, .92, -.24, .66, .05, .04); g.solid(0, 0, .56, .46)
        if side == "L": g.box("navy", 0, .92, .02, .40, .09, .30); g.box("wax", .01, .94, .01, .38, .05, .29, occ=False)
        crates(f"Crates_{side}", .42 if x < 5 else 9.58, .55, [(0, 0, 0, .74), (0, .68, 0, .56)])
        g = Group(f"Sandbags_{side}", 2.05 if x < 5 else 7.95, -.05)
        for (dx, y) in ((-.30, 0), (.30, 0), (0, .20)): g.box("sack", dx, y, 0, .56, .20, .34)
        g.solid(0, 0, 1.10, .32)
        bench(f"Bench_{side}", 2.4 if x < 5 else 7.6, 2.52)
        g = Group(f"Lantern_{side}"); lantern(g, 3.0 if x < 5 else 7.0, 5.1, 1.0)
    # the thing he asks you to do, laid out on the exact centre line
    g = table("Drill_table", 5, 4.72, 2.0, .84, .90, "oak", cloth="navy")
    g.box("walnut", 0, .905, -.20, 1.20, .05, .30, occ=False)
    for k in range(4): g.box("wood_dark", -.42+k*.28, .945, -.20, .20, .015, .20, occ=False)
    for k, c in enumerate(("gold", "green", "navy", "wine")): g.box(c, -.78+.02*(k % 2), .905+k*.05, .18, .19, .05, .19, occ=False)
    g = Group("Anvil", 5, 6.62); g.box("oak", 0, 0, 0, .56, .40, .46, grain="y"); g.box("iron", 0, .40, 0, .30, .14, .26); g.box("iron", 0, .54, 0, .66, .20, .30); g.box("iron", -.42, .60, 0, .22, .12, .20); g.solid(0, 0, .60, .46)
    g = Group("Dummy", 3.2, 4.35); g.box("oak", 0, 0, 0, .50, .08, .50); g.box("oak", 0, .08, .04, .10, 1.05, .10, grain="y"); g.box("sack", 0, .52, 0, .44, .52, .26); g.box("sack", 0, 1.08, 0, .28, .28, .24); g.box("oak", 0, .86, .02, .92, .07, .07); g.box("iron", 0, .70, -.135, .45, .04, .01, occ=False); art(g, "roundel", 0, .56, -.14, .52); g.solid(0, 0, .46, .40)
    return look([.30, .34, .47], [.26, .28, .37], [.19, .19, .24], [.08, .10, .16], 13, 30, [.66, .76, 1.0], .62, [62, -12, 0], [
        lamp("Window_L", 2.2, 2.4, 6.2, MOONLIT, 5.0, 8, True, "Daylight"), lamp("Window_R", 7.8, 2.4, 6.2, MOONLIT, 5.0, 8, True, "Daylight"),
        lamp("Brazier_L", 1.0, 1.35, 5.85, FLAME, 3.4, 5, mood="Fire"), lamp("Brazier_R", 9.0, 1.35, 5.85, FLAME, 3.4, 5, mood="Fire"),
        lamp("Table", 5, 3.3, 3.4, (1, .86, .66), 2.0, 5.5), lamp("Lantern_L", 3.0, 2.8, 4.8, AMBER, 1.0, 3.4, mood="Candle"), lamp("Lantern_R", 7.0, 2.8, 4.8, AMBER, 1.0, 3.4, mood="Candle"),
        lamp("Front", 5, 3.0, -.4, (.78, .85, 1), 2.4, 7)], .7, strips=strips,
        shafts=[shaft(1.6, 2.8, 3.0, 2.6, 4.2, 4.0, .24), shaft(7.2, 8.4, 3.0, 5.8, 7.4, 4.0, .24)],
        pools=[pool([2.9, .02, 3.4, 4.1, .02, 3.4, 3.2, .02, 5.6, 2.0, .02, 5.6], .10, 2, 3), pool([5.9, .02, 3.4, 7.1, .02, 3.4, 8.0, .02, 5.6, 6.8, .02, 5.6], .10, 2, 3)],
        sparks=[(1.0, .85, 6.3), (9.0, .85, 6.3)])

# ---------------------------------------------------------------- Case 3
def greenhouse():
    q = random.Random(5); strips = []
    shellg = Group("floor_kit"); w, d = 11*PPU/128, 12*PPU/128; shellg.quad("flags_pale", [(-.5, 0, -4.5), (10.5, 0, -4.5), (10.5, 0, 7.5), (-.5, 0, 7.5)], (0, 1, 0), [(0, 0), (w, 0), (w, d), (0, d)], .25)
    H, SILL = 3.5, .92
    def glass(name, L, turn, x, z, bays, skip=()):
        g = Group(name, x, z, turn); g.box("blocks_pale", 0, 0, -.12, L, SILL-.08, .24, cut=.35); g.box("stone", 0, SILL-.08, -.16, L, .08, .36, cut=.4); g.box("stone", 0, 0, -.16, L, .12, .32, cut=.5, occ=False)
        bw = L/bays
        for k in range(bays):
            a = -L/2+k*bw; g.quad("glazing", [(a, SILL, -.03), (a+bw, SILL, -.03), (a+bw, H, -.03), (a, H, -.03)], (0, 0, -1), [(0, 0), (round(bw/.55), 0), (round(bw/.55), 4), (0, 4)])
            for j in range(9):                                                                     # an iron arch over every bay
                t0, t1 = math.pi*j/9, math.pi*(j+1)/9; cx = a+bw/2; r = bw/2-.05
                p0, p1 = (cx-r*math.cos(t0), H-.02+r*.62*math.sin(t0)), (cx-r*math.cos(t1), H-.02+r*.62*math.sin(t1)); g.quad("verd", [(p0[0], p0[1]-.05, -.07), (p1[0], p1[1]-.05, -.07), (p1[0], p1[1]+.05, -.07), (p0[0], p0[1]+.05, -.07)], (0, 0, -1), [(0, 0), (.2, 0), (.2, .1), (0, .1)])
        for k in range(bays+1): a = -L/2+k*bw; g.box("verd", a, SILL, -.08, .13, H-SILL+.06, .13, grain="y"); g.box("verd", a, H, -.08, .22, .10, .20)
        g.box("verd", 0, H, -.08, L, .08, .12, cut=.5); g.box("verd", 0, 2.35, -.06, L, .06, .07, cut=.5, occ=False); return g
    glass("wall_back", 11, 0, 5, 7.5, 5); glass("wall_left", 12, 3, -.5, 1.5, 6); glass("wall_right", 12, 1, 10.5, 1.5, 6)
    s = Group("sky_kit", 0, 0); m = "morning"
    s.quad(m, [(-6, -.6, 9.6), (16, -.6, 9.6), (16, 6.4, 9.6), (-6, 6.4, 9.6)], (0, 0, -1), [(0, 0), (1, 0), (1, 1), (0, 1)])
    s.quad(m, [(-3.4, -.6, -10), (-3.4, -.6, 12), (-3.4, 6.4, 12), (-3.4, 6.4, -10)], (1, 0, 0), [(.0, 0), (.6, 0), (.6, 1), (.0, 1)]); s.quad(m, [(13.4, -.6, 12), (13.4, -.6, -10), (13.4, 6.4, -10), (13.4, 6.4, 12)], (-1, 0, 0), [(.0, 0), (.6, 0), (.6, 1), (.0, 1)])
    # the shed door, with mud coming in from it
    g = Group("ShedDoor", -.30, 1.75, 3); g.box("oak", 0, 0, 0, 1.24, 2.26, .10, grain="y"); r = REG["sheddoor"]; A = K.AS; g.quad("atlas", [(-.52, .06, -.06), (.52, .06, -.06), (.52, 2.14, -.06), (-.52, 2.14, -.06)], (0, 0, -1), [(r[0]/A, 1-(r[1]+r[3])/A), ((r[0]+r[2])/A, 1-(r[1]+r[3])/A), ((r[0]+r[2])/A, 1-r[1]/A), (r[0]/A, 1-r[1]/A)]); g.box("stone", 0, 0, -.22, 1.3, .06, .40); g.box("snow", 0, 2.26, -.02, 1.3, .06, .16, occ=False)
    # the bench the cotton is caught on
    g = table("PottingBench", 4.55, 4.78, 1.80, .82, .92, "oak"); g.box("oak", 0, .26, 0, 1.62, .05, .66); g.box("oak", 0, .92, .36, 1.80, .26, .05); g.box("oak", -.86, .92, .10, .05, .18, .56); g.box("oak", .86, .92, .10, .05, .18, .56)
    for (x, z, s_, y) in ((.62, .18, .22, .92), (.40, .22, .18, .92), (.60, .16, .19, 1.12), (-.60, .06, .20, .31), (-.32, .04, .22, .31), (.05, .06, .24, .31), (.42, .04, .20, .31)): g.box("terra", x, y, z, s_, s_*.92, s_); g.box("soil", x, y+s_*.92-.01, z, s_*.74, .012, s_*.74, occ=False)
    g.box("soil", -.08, .92, .10, .46, .07, .30); g.box("soil", -.06, .98, .12, .28, .06, .18); g.box("steel", .22, .925, -.12, .20, .02, .08); g.box("oak", .36, .925, -.12, .14, .035, .035); art(g, "belljar", -.60, .92, .12, .85)
    for k in range(3): g.box(("cream", "gold", "wine")[k], -.62+k*.13, .925, -.22+.02*k, .11, .012, .15, occ=False)
    def bed(name, x, z, w, d, plants, sx=1):
        g = Group(name, x, z); g.box("oak", 0, 0, 0, w, .40, d, cut=.4); g.box("soil", 0, .39, 0, w-.12, .02, d-.12, cut=.3, occ=False); g.solid(0, 0, w-.04, d-.04)
        for (reg, dx, dz, sc) in plants: art(g, reg, dx, .38, dz, sc)
        for k in range(int(w*d*9)): s_ = q.uniform(.07, .16); g.box("leaves", q.uniform(-w/2+.10, w/2-.10), .38, q.uniform(-d/2+.10, d/2-.10), s_, s_*.8, s_, occ=False)
        return g
    bed("Bed_left", .28, 5.05, .86, 2.9, [("flowers1", -.05, 1.25, 1.1), ("fern", .10, .72, .9), ("flowers0", -.06, .20, 1.1), ("flowers3", .10, -.34, 1.0), ("flowers2", -.05, -.80, 1.1), ("flowers0", .08, -1.28, 1.0)])
    bed("Bed_right", 9.78, 5.80, .84, 2.5, [("flowers2", .06, 1.05, 1.1), ("flowers0", -.10, .56, 1.1), ("fern", .10, .08, .9), ("flowers1", -.08, -.44, 1.1), ("flowers3", .10, -.96, 1.0)])
    bed("Bed_front", 9.80, .85, .80, 1.6, [("flowers1", 0, .52, 1.0), ("flowers2", -.06, .04, 1.1), ("flowers0", .06, -.50, 1.0)])
    def tree(name, reg, x, z, sc): g = Group(name, x, z); art(g, reg, 0, 0, 0, sc); g.solid(0, 0, .42, .36); K.OCC.append((x-.25, 0, z-.2, x+.25, .4, z+.2)); K.OWNER.append(name)
    tree("Palm_a", "palm", 1.55, 6.85, 1.35); tree("Orange_a", "orange", 6.35, 6.85, 1.22); tree("Orange_b", "orange", 9.9, 7.0, 1.05); tree("Palm_b", "palm", 10.0, 3.55, 1.05); tree("Fern_a", "fern", .30, .45, 1.15)
    g = Group("Barrow", 3.15, 6.55); g.box("green", 0, .28, 0, .86, .30, .52); g.box("soil", 0, .55, 0, .74, .06, .42, occ=False); g.box("oak", .62, .40, -.18, .56, .05, .05); g.box("oak", .62, .40, .18, .56, .05, .05); g.box("iron", -.50, 0, 0, .34, .34, .08); g.box("oak", .28, 0, -.18, .05, .28, .05); g.box("oak", .28, 0, .18, .05, .28, .05); art(g, "flowers1", -.05, .56, .0, .8); g.solid(.10, 0, 1.2, .50)
    g = Group("Sacks", 4.55, 6.90); g.box("sack", -.22, 0, 0, .46, .52, .30); g.box("sack", .24, 0, -.04, .44, .44, .30); g.box("sack", .02, 0, -.30, .50, .22, .26); g.box("soil", .24, .43, -.04, .30, .03, .18, occ=False); g.solid(0, -.08, .92, .56)
    # the watering can, in brass, and big enough to be seen for what it is: a round body, a rim, a hoop to carry it by and a rose on its spout
    g = Group("Can", 5.75, 5.35); g.box("gold", 0, 0, 0, .36, .32, .24); g.box("gold", 0, 0, 0, .26, .32, .34); g.box("copper", 0, .32, 0, .30, .04, .28, occ=False); g.box("copper", 0, .02, 0, .39, .04, .37, occ=False)
    for x_, y_ in ((-.13, .36), (.09, .36)): g.box("gold", x_, y_, 0, .045, .15, .05, occ=False)
    g.box("gold", -.02, .50, 0, .265, .045, .05, occ=False)
    for k in range(4): g.box("gold", .20+k*.075, .08+k*.075, 0, .10, .085, .065, occ=False)
    g.box("copper", .50, .36, 0, .09, .13, .15, occ=False); g.solid(.06, 0, .46, .30)
    g = Group("PotStack", 6.85, 6.05)
    for k in range(4): s_ = .30-k*.02; g.box("terra", .01*(k % 2), k*.10, 0, s_, .14, s_)
    g.box("terra", .34, 0, -.12, .24, .22, .24); g.solid(.12, -.04, .56, .40)
    g = Group("BirdBath", 6.55, 3.55); g.box("stone", 0, 0, 0, .44, .10, .44); g.box("stone", 0, .10, 0, .18, .50, .18, grain="y"); g.box("stone", 0, .60, 0, .64, .12, .64); g.box("water", 0, .70, 0, .50, .03, .50, occ=False); g.solid(0, 0, .52, .52)
    g = Group("TeaTable", 1.15, 3.05); g.box("white", 0, .60, 0, .60, .04, .60); g.box("white", 0, 0, 0, .07, .60, .07); g.box("white", 0, 0, 0, .34, .04, .34); g.box("cream", -.12, .64, .02, .18, .15, .16); g.box("cream", -.25, .69, .02, .10, .04, .04, occ=False); g.box("cream", .14, .64, -.10, .12, .07, .11); g.solid(0, 0, .56, .56)
    for (x, z, reg, y, sc) in ((2.35, 5.95, "basket", 2.10, 1.25), (5.10, 6.35, "basket", 2.25, 1.2), (7.75, 5.95, "basket", 2.10, 1.25)): g = Group(f"Basket_{x}", x, z); art(g, reg, 0, y, 0, sc); g.box("iron", 0, y+46/PPU*sc-.03, 0, .025, K.WH+.4-(y+46/PPU*sc), .025, occ=False)
    g = Group("Ivy", 0, 7.28); [art(g, "ivy", x, 1.75, 0, 1.0) for x in (-.05, 2.8, 5.02, 9.4)]
    g = Group("weeds_kit"); [art(g, "tuft", x, 0, z, .7) for (x, z) in ((.95, 6.95), (5.35, 6.95), (8.95, 6.9), (9.0, 2.0), (3.5, 6.0), (.75, 2.35), (7.2, 7.0), (10.1, -.4))]
    return look([.36, .47, .66], [.31, .39, .46], [.24, .27, .24], [.62, .74, .80], 16, 46, [1.0, .88, .64], 2.25, [42, 200, 0], [
        lamp("Glass_Back", 3.7, 3.3, 5.2, (1, .95, .82), 2.6, 8, mood="Daylight"), lamp("Sun_Right", 8.6, 2.6, 6.2, (1, .86, .60), 2.6, 6, mood="Daylight"), lamp("Foliage_L", 1.4, 1.6, 4.6, (.72, 1, .66), 1.0, 5), lamp("Foliage_R", 8.8, 1.6, 4.8, (.72, 1, .66), 1.0, 5),
        lamp("Front", 5, 3.2, -.2, (.90, .96, 1), 2.0, 9), lamp("Bench", 4.4, 2.4, 3.2, (1, .96, .86), 1.4, 5)], .85, bg=(.62, .74, .84), exposure=.12, contrast=9, saturation=6, bloom=1.0, threshold=.92, vignette=.20, shadow_tint=(.45, .50, .58), light_tint=(.56, .50, .43), strips=strips,
        shafts=[shaft(7.2, 9.2, 3.4, 4.8, 7.4, 3.6, .30, (1, .86, .58)), shaft(2.6, 4.4, 3.4, .6, 2.8, 3.8, .22, (1, .88, .64))])

# ---------------------------------------------------------------- Case 4
def backstage():
    q = random.Random(9)
    shell("boards_stage", "brick_dark", "brick_dark", "wood_dark", 1.0, "wood_dark", side_upper="brick_dark")
    # the way onto the stage, and everything the audience gets: heat, colour, noise
    g = Group("Wings", .55, 0)
    for k, z in enumerate((6.9, 5.35)): g.box("drapes", -.35+.10*k, 0, z, .95, K.WH-.05, .16, grain="y", occ=k == 0); g.box("gold", -.35+.10*k, .10, z-.09, .95, .07, .02, occ=False)
    g.solid(-.35, 6.9, .95, .3); g.solid(-.25, 5.35, .95, .3)
    g = Group("curtain_kit")
    for x, w in ((1.7, 1.5), (9.75, 1.3)): g.box("drapes", x, 0, 7.30, w, K.WH, .20, grain="y", occ=False); g.box("gold", x, .12, 7.19, w, .08, .02, occ=False)
    g.box("drapes", 5, 3.42, 7.16, 11, .58, .16, grain="y", occ=False); g.box("gold", 5, 3.38, 7.07, 11, .07, .03, occ=False)
    g.box("iron", 5, 3.30, 5.6, 11, .05, .05, occ=False)
    g = Group("Sandbag_ropes")
    for x, y in ((2.15, 2.35), (4.95, 2.92), (7.30, 2.45)): g.box("cream", x, y+.40, 5.6, .03, K.WH-y-.4, .03, occ=False); g.box("sack", x, y, 5.6, .26, .40, .22, occ=False)
    # flown scenery, hung wherever there was room
    g = Group("Scenery", 0, 6.85); art(g, "moon", 7.05, 2.30, .1, 1.1); art(g, "cloud", 8.35, 2.42, .05, 1.05); art(g, "cloud", 4.75, 2.70, .1, .8); [g.box("cream", x, y, .02, .02, K.WH-y, .02, occ=False) for x, y in ((6.95, 3.5), (8.35, 3.1), (4.75, 3.2))]
    # her glass. It is taller than she is, which was her one condition.
    g = Group("GreatMirror", 3.4, 6.55); g.box("gold", 0, .10, .04, 1.36, 2.42, .10); g.box("walnut", 0, 0, .02, 1.56, .14, .52); g.box("gold", 0, 2.52, .02, .86, .14, .14); g.box("gold", 0, 2.66, .02, .40, .12, .12)
    m = K.TEX["mirror"]; g.quad("mirror", [(-.58, .20, -.02), (.58, .20, -.02), (.58, 2.42, -.02), (-.58, 2.42, -.02)], (0, 0, -1), [(0, 0), (1, 0), (1, 1), (0, 1)]); g.quad("pane", [(-.58, .20, -.03), (.58, .20, -.03), (.58, 2.42, -.03), (-.58, 2.42, -.03)], (0, 0, -1), [(0, 0), (1, 0), (1, 2), (0, 2)])
    for sx in (-1, 1): g.box("gold", sx*.66, 0, .02, .09, .40, .60)
    g.solid(0, .05, 1.5, .5)
    # the dressing table, bulbs all the way round
    g = table("DressingTable", 9.62, 3.55, .78, 1.55, .80, "walnut"); g = Group("DressingMirror", 10.14, 3.55, 1); g.box("walnut", 0, .80, 0, 1.30, 1.16, .08); g.quad("mirror", [(-.50, .92, -.06), (.50, .92, -.06), (.50, 1.84, -.06), (-.50, 1.84, -.06)], (0, 0, -1), [(0, 0), (1, 0), (1, 1), (0, 1)])
    for k in range(5): g.box("bulb", -.56+k*.28, 1.87, -.08, .08, .08, .08, occ=False)
    for sx in (-1, 1): [g.box("bulb", sx*.57, .98+j*.28, -.08, .08, .08, .08, occ=False) for j in range(3)]
    g = Group("Paints", 9.62, 3.55)
    for (x, z, t, w, h) in ((-.18, -.50, "wine", .10, .12), (-.02, -.58, "gold", .08, .16), (.12, -.44, "cream", .13, .06), (-.22, .40, "navy", .10, .14), (.02, .52, "wine", .16, .05), (.14, .30, "cream", .09, .10)): g.box(t, x, .80, z, w, h, w, occ=False)
    stool("PowderStool", 8.80, 3.95, "walnut", "wine")
    # costumes, more of them than there are parts
    g = Group("Rail", 8.45, 6.55); w = 2.0; g.box("iron", 0, 1.62, 0, w, .05, .05, occ=False)
    for sx in (-1, 1): g.box("iron", sx*w/2, .06, 0, .05, 1.60, .05); g.box("iron", sx*w/2, 0, 0, .07, .07, .52)
    for k in range(9): art(g, f"costume{(k*3) % 7}", -.84+k*.21, .44+.03*(k % 3), -.06+.05*(k % 2), 1.02)
    g.solid(0, 0, w, .46)
    g = Group("HatBoxes", 6.95, 6.80); g.box("wine", 0, 0, 0, .52, .30, .46); g.box("gold", 0, .30, 0, .55, .05, .49); g.box("navy", .04, .35, .02, .42, .26, .38); g.box("cream", .04, .61, .02, .45, .05, .41); g.box("iron", .04, .66, .02, .22, .22, .20); g.box("iron", .04, .66, .02, .36, .03, .32); g.box("wine", .04, .70, .02, .23, .05, .21); g.solid(0, 0, .52, .46)
    # the crate the thread is on, and its friends
    crates("Crates_thread", 8.40, 5.42, [(0, 0, 0, .96)]); crates("Crates_front", .55, .15, [(0, 0, 0, .82), (.06, .75, .05, .60)]); crates("Crates_low", 7.05, -.05, [(0, 0, 0, .62), (.66, 0, .10, .46)])
    # the glass case, standing open
    g = table("DisplayCase", 4.60, 4.72, 1.20, .74, .86, "walnut", cloth="wine")
    g.box("gold", 0, .86, 0, 1.12, .05, .66, occ=False); g.box("wine", 0, .905, 0, 1.02, .02, .58, occ=False)
    for sx in (-1, 1):
        for sz in (-1, 1): g.box("gold", sx*.54, .90, sz*.31, .035, .66, .035, grain="y", occ=False)
    for (z, ww) in ((.31, 1.12), (-.31, 1.12)): g.box("gold", 0, 1.54, z, ww, .035, .035, occ=False)
    for sx in (-1, 1): g.box("gold", sx*.54, 1.54, 0, .035, .035, .62, occ=False)
    g.quad("pane", [(-.54, .92, .30), (.54, .92, .30), (.54, 1.55, .30), (-.54, 1.55, .30)], (0, 0, -1), [(0, 0), (1, 0), (1, 1), (0, 1)])
    g.quad("pane", [(-.54, 1.57, .31), (.54, 1.57, .31), (.54, 2.12, .56), (-.54, 2.12, .56)], (0, .4, -.9), [(0, 0), (1, 0), (1, 1), (0, 1)]); g.box("gold", 0, 2.11, .56, 1.12, .035, .035, occ=False)
    # a trunk, a ladder, a herring
    g = Group("Trunk", 1.05, 3.55); g.box("walnut", 0, 0, 0, .98, .48, .60); g.box("gold", 0, .44, 0, 1.0, .05, .62, occ=False); g.box("wine", 0, .49, .24, .96, .46, .08); g.box("walnut", 0, .47, .30, 1.0, .52, .06); g.box("cream", -.20, .47, -.04, .42, .10, .36, occ=False); g.box("navy", .24, .47, -.02, .36, .14, .34, occ=False)
    for x in (-.40, .40): g.box("gold", x, 0, -.31, .07, .48, .02, occ=False)
    g.solid(0, .03, .98, .66)
    g = Group("Herring", 5.55, 6.92); g.box("oak", 0, 0, .08, .06, .62, .06, grain="y"); g.box("oak", 0, 0, .05, .50, .05, .40); art(g, "herring", 0, .42, 0, 1.0); g.solid(0, .05, .7, .3)
    g = Group("Ladder", 6.0, 0); [g.box("oak", 1.02+sx*.20, 0, 7.02, .06, 2.3, .06, grain="y", occ=False) for sx in (-1, 1)]; [g.box("oak", 1.02, .28+k*.32, 7.0, .40, .05, .05, occ=False) for k in range(6)]
    g = Group("Bills", 0, 7.44); [art(g, f"bill{i % 2}", x, y, 0, 1.0) for i, (x, y) in enumerate(((2.75, 1.10), (4.62, 1.32), (5.28, 1.62), (9.35, 1.60)))]
    g = Group("LatchFrame", 6.0, 7.46); g.box("wood_dark", 0, .84, .0, 1.22, 1.24, .05, front=None); g.box("walnut", -.60, .84, -.04, .10, 1.24, .08, grain="y"); g.box("walnut", .60, .84, -.04, .10, 1.24, .08, grain="y"); g.box("walnut", 0, 2.02, -.04, 1.32, .10, .10); g.box("walnut", 0, .80, -.06, 1.32, .08, .14)
    # the working light: one bare lamp on a stand, which is the only honest thing here
    g = Group("GhostLight", 8.55, 1.95); g.box("iron", 0, 0, 0, .40, .05, .40); g.box("iron", 0, .05, 0, .05, 1.35, .05, grain="y"); g.box("iron", 0, 1.40, 0, .12, .08, .12, occ=False); g.box("glow", 0, 1.48, 0, .12, .16, .12, occ=False); [g.box("iron", sx*.10, 1.46, sz*.10, .02, .24, .02, occ=False) for sx in (-1, 1) for sz in (-1, 1)]; g.solid(0, 0, .36, .36)
    g = Group("rope_kit"); [g.box("cream", 3.55+.16*math.cos(a), .0, .15+.13*math.sin(a), .10, .05, .08, occ=False) for a in [k*.52 for k in range(12)]]
    return look([.13, .13, .22], [.12, .10, .16], [.10, .07, .08], [.03, .03, .06], 12, 28, [.50, .58, .95], .28, [58, 24, 0], [
        lamp("Stage", .1, 2.3, 4.1, (1, .46, .20), 7.5, 7.5, True, "Fire"), lamp("Stage_high", .5, 3.0, 6.1, (1, .30, .34), 3.0, 5),
        lamp("Bulbs", 9.45, 1.75, 3.45, (1, .78, .46), 3.6, 4.2), lamp("Ghost", 8.45, 1.85, 1.75, (.78, .88, 1), 4.0, 6.0, True), lamp("Latch", 6.0, 2.5, 5.9, (1, .80, .52), 1.9, 2.8),
        lamp("Case", 4.6, 2.6, 4.0, (1, .84, .60), 2.0, 3.0), lamp("Rail", 8.5, 2.5, 5.6, (.66, .56, 1), 2.4, 4), lamp("Mirror", 3.0, 2.2, 3.2, (.62, .72, 1), 1.5, 3), lamp("Front", 4.6, 3.0, -.6, (.72, .74, 1), 4.6, 9)], .8,
        contrast=10, saturation=12, bloom=1.4, vignette=.36, shadow_tint=(.48, .47, .58), shafts=[shaft(-.4, .2, 3.6, 2.2, 5.0, 3.6, .17, (1, .48, .24), 4.4), shaft(-.4, .1, 3.7, 1.5, 3.4, 1.8, .12, (1, .36, .30), 3.0)])

# ---------------------------------------------------------------- Case 5
GEARS = []
def gear(name, x, y, z, r, teeth, t="gold", speed=20, depth=.10, hub="iron"):
    """A wheel that turns. Built about its own middle so Unity can spin the group."""
    g = Group(f"spin_{name}", x, z); GEARS.append(dict(name=f"spin_{name}", x=x, y=y, z=z, speed=speed)); n = 24; T = K.TEX[t]
    def ring(r0, r1, zz, tt):
        for k in range(n):
            a, b = 2*math.pi*k/n, 2*math.pi*(k+1)/n; P = [(r0*math.cos(a), y+r0*math.sin(a), zz), (r1*math.cos(a), y+r1*math.sin(a), zz), (r1*math.cos(b), y+r1*math.sin(b), zz), (r0*math.cos(b), y+r0*math.sin(b), zz)]
            g.quad(tt, P, (0, 0, -1), [(p[0], p[1]) for p in P])
    ring(r*.66, r*.92, -depth/2, t); ring(0, r*.24, -depth/2-.01, t); ring(0, r*.10, -depth/2-.02, hub)
    for k in range(n):                                                                           # the rim you see edge-on
        a, b = 2*math.pi*k/n, 2*math.pi*(k+1)/n; g.quad(t, [(r*.92*math.cos(a), y+r*.92*math.sin(a), -depth/2), (r*.92*math.cos(b), y+r*.92*math.sin(b), -depth/2), (r*.92*math.cos(b), y+r*.92*math.sin(b), depth/2), (r*.92*math.cos(a), y+r*.92*math.sin(a), depth/2)], (math.cos((a+b)/2), math.sin((a+b)/2), 0), [(0, 0), (.3, 0), (.3, .1), (0, .1)])
    def bar(a, r0, r1, w, zz):
        c, s_ = math.cos(a), math.sin(a); P = [(r0*c+w*s_, y+r0*s_-w*c, zz), (r1*c+w*s_, y+r1*s_-w*c, zz), (r1*c-w*s_, y+r1*s_+w*c, zz), (r0*c-w*s_, y+r0*s_+w*c, zz)]; g.quad(t, P, (0, 0, -1), [(p[0], p[1]) for p in P])
    for k in range(5): bar(2*math.pi*k/5+.3, r*.2, r*.7, r*.07, -depth/2)
    for k in range(teeth): bar(2*math.pi*k/teeth, r*.90, r*1.06, math.pi*r/teeth*.5, -depth/2)

def workshop():
    GEARS.clear(); strips = []
    shell("flags_shop", "brick_shop", "brick_shop", "wood_dark", 1.05, "wood_dark"); posts((.05, 3.55, 6.95, 9.95), t="wood_dark")
    g = Group("beam_kit"); g.box("wood_dark", 5, 3.62, 6.7, 11, .22, .22, cut=.5, occ=False); g.box("copper", 5, 3.30, 7.30, 11, .09, .09, cut=.5, occ=False); g.box("copper", 7.30, 1.95, 7.34, .09, 1.4, .09, occ=False); g.box("copper", .55, 0, 7.30, .09, 3.3, .09, occ=False)
    # the wall that tells the time eleven ways, none of them early
    g = Group("Clocks", 0, 7.40)
    for (r_, x, y, sc) in (("clock", 3.92, 1.62, 1.15), ("dialclock0", 4.62, 2.50, 1.1), ("dialclock1", 5.30, 2.80, 1.0), ("dialclock2", 5.05, 1.92, 1.1), ("dialclock1", 5.90, 2.30, 1.2), ("dialclock0", 6.42, 2.78, .85), ("clock", 6.50, 1.40, .95), ("dialclock2", 4.45, 1.56, .75), ("dialclock0", 5.75, 1.56, .95)): art(g, r_, x, y, 0, sc)
    g = Group("Pegboard", 1.42, 7.42); art(g, "pegboard", 0, 1.30, 0, .78)
    g = Group("HighWindow", 8.32, 0); window(g, 0, 1.70, 1.10, 1.42, strips, "wood_dark", cols=2, rows=3); strips[-1]["x"] = 8.32
    # the machine: drive wheel, idler, governor. It is not for anything any more.
    g = Group("Machine", 1.12, 6.72); g.box("iron", -.05, 0, 0, 1.72, .16, .72); g.box("wood_dark", -.62, .16, .04, .52, .92, .52); g.box("copper", -.62, 1.08, .04, .36, .30, .36); g.box("gold", -.62, 1.38, .04, .12, .16, .12); art(g, "gauge0", -.62, .62, -.24, .8); g.box("iron", .30, .16, .16, 1.0, .70, .12); g.solid(-.10, 0, 1.70, .72)
    gear("drive", 1.40, .94, 6.42, .50, 18, "gold", 18); gear("idler", 2.02, 1.28, 6.46, .28, 10, "copper", -32.4); gear("small", .76, 1.36, 6.46, .22, 8, "steel", -40.5)
    gear("wall_a", 9.55, 2.62, 7.32, .46, 16, "copper", 10); gear("wall_b", 10.02, 1.98, 7.30, .32, 11, "gold", -14.5)
    # the forge
    g = Group("Forge", 9.55, 6.55); g.box("brick", 0, 0, 0, 1.40, .82, 1.05, cut=.4); g.box("stone", 0, .82, 0, 1.46, .08, 1.11); g.box("coals", 0, .88, -.06, .86, .08, .62, occ=False); g.box("brick", 0, .90, .42, 1.40, .52, .22, cut=.4); g.box("iron", 0, 1.42, .16, 1.30, .10, .84); g.box("iron", 0, 1.52, .22, .90, .26, .62); g.box("iron", 0, 1.78, .28, .50, 2.2, .42, grain="y", occ=False); g.box("coals", 0, .20, -.53, .46, .22, .02, occ=False); g.box("steel", -.44, .92, -.34, .60, .04, .04, occ=False); g.solid(0, 0, 1.46, 1.11); K.HALOS.append(dict(g="", x=9.55, y=1.10, z=6.30, r=1.5))
    strips.append(dict(tex="flames", x=9.55, y=1.16, z=6.44, w=.80, h=.46, frames=8, fps=9))
    g = Group("Bellows", 8.45, 6.60); g.box("oak", 0, .20, 0, .52, .08, .46); g.box("wine", 0, .28, 0, .46, .20, .40); g.box("oak", 0, .48, 0, .54, .06, .48); g.box("iron", .36, .30, 0, .28, .07, .07); g.box("oak", 0, 0, 0, .40, .20, .34); g.solid(0, 0, .54, .46)
    g = Group("Anvil", 8.40, 4.80); g.box("oak", 0, 0, 0, .52, .44, .46, grain="y"); g.box("iron", 0, .44, 0, .28, .13, .26); g.box("iron", 0, .57, 0, .64, .19, .30); g.box("iron", -.42, .63, 0, .24, .11, .18); g.box("oak", .10, .77, -.02, .44, .05, .05, occ=False); g.box("steel", .30, .74, -.02, .12, .12, .18, occ=False); g.solid(0, 0, .56, .46)
    g = Group("Trough", 9.80, 4.55); g.box("oak", 0, 0, 0, .66, .46, .92, grain="y"); g.box("iron", 0, .34, 0, .68, .05, .94, occ=False); g.box("water", 0, .44, 0, .54, .03, .80, occ=False); g.solid(0, 0, .66, .92)
    # the long bench. Read it left to right.
    g = Group("LongBench", 5.0, 5.52); g.box("oak", 0, .82, 0, 4.50, .09, .98, cut=.4); g.box("oak", 0, .70, -.44, 4.40, .12, .05, cut=.5); g.box("oak", 0, .91, .46, 4.50, .20, .05, cut=.5); g.box("oak", 0, .22, .04, 4.20, .05, .70, cut=.5)
    for x in (-2.10, 0, 2.10):
        for z in (-.38, .38): g.box("oak", x, 0, z, .12, .82, .12, grain="y")
    for k, (t, w, h, d) in enumerate((("crate", .40, .34, .40), ("copper", .28, .26, .28), ("wine", .42, .16, .34), ("steel", .36, .22, .34), ("sack", .44, .28, .36), ("crate", .38, .32, .38), ("gold", .24, .22, .24), ("navy", .40, .18, .32))): g.box(t, -1.80+k*.51, .27, .06, w, h, d)
    g.box("steel", -.78, .91, .10, .26, .10, .20); g.box("steel", -.78, 1.01, .10, .10, .14, .18); g.box("oak", -.78, .96, -.08, .30, .03, .03, occ=False)                       # vice
    for k, c in enumerate(("gold", "copper", "steel", "gold")): g.box(c, .98+k*.17, .91, -.24+.05*(k % 2), .10, .05+.03*(k % 3), .10, occ=False)
    g.box("glass", 2.02, .97, .20, .10, .20, .10, occ=False) if "glass" in K.TEX else None
    g.box("copper", 1.98, .91, .20, .16, .08, .16, occ=False); g.box("glow", 1.98, .99, .20, .07, .15, .07, occ=False); g.box("copper", 1.98, 1.14, .20, .12, .05, .12, occ=False)
    g.box("iron", -2.02, .91, .22, .18, .04, .18, occ=False); g.box("iron", -2.02, .95, .22, .04, .46, .04, occ=False); g.box("green", -1.90, 1.36, .10, .30, .12, .20, occ=False); g.box("bulb", -1.90, 1.34, .10, .12, .03, .10, occ=False)
    for (x, r_) in ((-.30, "dialclock1"), (1.45, "dialclock0")): art(g, r_, x, .91, .30, .72)
    g.solid(.04, 0, 4.30, .98)
    stool("Stool_a", 5.0, 4.32, "oak", "green"); stool("Stool_left", 2.2, 2.92, "oak", "green"); stool("Stool_right", 7.8, 3.45, "oak", "green")
    g = Group("PartsShelf", -.16, 4.45, 3); g.box("wood_dark", 0, 0, .02, 1.92, .10, .42)
    for x in (-.93, .93): g.box("wood_dark", x, 0, 0, .07, 1.72, .42, grain="y")
    for k in range(4): g.box("wood_dark", 0, .10+k*.52, 0, 1.86, .05, .42)
    q = random.Random(12)
    for k in range(3):
        x = -.84
        while x < .74: w = q.uniform(.14, .30); h = q.uniform(.14, .36); g.box(q.choice(["copper", "gold", "steel", "wine", "green", "crate", "cream", "navy"]), x+w/2, .15+k*.52, -.02, w-.03, h, .28, occ=False); x += w
    g.solid(0, 0, 1.92, .44)
    g = Group("CoalBin", 7.55, 6.92); g.box("iron", 0, 0, 0, .60, .44, .50); g.box("wood_dark", 0, .42, 0, .50, .08, .40, occ=False); g.box("oak", .20, .30, -.10, .05, .74, .05, grain="y"); g.solid(0, 0, .60, .50)
    crates("Crates_right", 9.72, .45, [(0, 0, 0, .80), (-.05, .73, 0, .58)]); g = Group("Barrel", .30, .60); g.box("oak", 0, 0, 0, .62, .82, .62, grain="y"); g.box("iron", 0, .16, 0, .65, .06, .65); g.box("iron", 0, .60, 0, .65, .06, .65); [g.box(t, dx, .62, dz, .05, .72, .05, grain="y", occ=False) for (t, dx, dz) in (("oak", -.12, 0), ("steel", .10, .08), ("copper", .02, -.12))]; g.solid(0, 0, .62, .62)
    g = Group("hang_kit"); [lantern(g, x, 6.1, d) for x, d in ((3.55, 1.05), (6.95, 1.05))]
    g = Group("Safe", 9.95, 2.35); g.box("steel", 0, 0, 0, .70, .92, .70); g.box("iron", 0, .08, -.36, .58, .76, .04); g.box("gold", .12, .42, -.40, .14, .14, .04, occ=False); g.box("gold", -.18, .36, -.40, .05, .24, .04, occ=False); g.solid(0, 0, .70, .74)
    L = look([.30, .27, .33], [.27, .21, .20], [.20, .15, .12], [.10, .07, .07], 13, 30, [1, .82, .62], .55, [56, -28, 0], [
        lamp("Forge", 9.35, 1.65, 5.60, (1, .47, .18), 5.6, 7, True, "Fire"), lamp("Bench", 5.0, 3.3, 3.6, (1, .84, .60), 3.6, 6.5, True), lamp("Right", 9.0, 2.6, 1.6, (1, .80, .62), 1.7, 4.5), lamp("Lantern_a", 3.55, 2.7, 5.8, AMBER, 1.6, 4, mood="Candle"), lamp("Lantern_b", 6.95, 2.7, 5.8, AMBER, 1.6, 4, mood="Candle"),
        lamp("Machine", 1.4, 2.4, 5.4, (1, .70, .40), 2.2, 4), lamp("Window", 8.3, 2.7, 6.3, MOONLIT, 1.6, 4, mood="Daylight"), lamp("Front", 4.6, 3.0, -.4, (1, .84, .70), 2.4, 7), lamp("Left", 2.2, 2.4, 2.4, (1, .80, .56), 1.6, 4.5)], .75,
        bloom=1.2, saturation=2, strips=strips, sparks=[(9.55, 1.0, 6.3)])
    L["spins"] = list(GEARS); return L

# ---------------------------------------------------------------- Case 6
def lecture():
    strips = []
    shell("parquet", "plaster_blue", "panel_navy", "walnut", 1.25, "walnut"); posts((.12, 2.62, 7.38, 9.88))
    g = Group("TallWindow", 1.36, 0); window(g, 0, .92, 1.62, 2.70, strips, "walnut", cols=3, rows=5); strips[-1]["x"] = 1.36
    for sx in (-1, 1): g.box("drapes_navy", sx*1.02, .30, 7.24, .34, 3.40, .18, grain="y", occ=False)
    g.box("brass", 0, 3.68, 7.22, 2.5, .06, .06, occ=False)
    # the boards, still going
    g = Group("Blackboards", 5.0, 7.38); r = K.TEX["chalkboard"]; g.box("oak", 0, 1.06, .02, 4.50, 2.24, .08); g.quad("chalkboard", [(-2.12, 1.18, -.04), (2.12, 1.18, -.04), (2.12, 3.16, -.04), (-2.12, 3.16, -.04)], (0, 0, -1), [(0, 0), (1, 0), (1, 1), (0, 1)]); g.box("oak", 0, 1.02, -.10, 4.50, .07, .20); g.box("cream", -.9, 1.09, -.12, .16, .03, .03, occ=False); g.box("cream", .5, 1.09, -.14, .10, .03, .03, occ=False); g.box("wine", 1.4, 1.09, -.12, .22, .07, .09, occ=False)
    # one candle. There used to be more light in here.
    g = Group("Lectern", 5.0, 5.80); g.box("walnut", 0, 0, 0, .74, .12, .60); g.box("walnut", 0, .12, 0, .52, .82, .42, grain="y"); g.box("gold", 0, .54, -.22, .30, .06, .02, occ=False); g.box("walnut", 0, .94, 0, .92, .08, .62); g.box("walnut", 0, 1.02, -.30, .92, .05, .04); g.box("wine", -.10, 1.02, .02, .46, .05, .34, occ=False); g.box("paperwhite", -.21, 1.07, .02, .20, .03, .30, occ=False); g.box("paperwhite", .01, 1.07, .02, .20, .03, .30, occ=False); candle(g, .34, 1.02, .08, .24); g.solid(0, 0, .86, .60)
    # twelve seats, all empty
    def desk(name, x, z, things):
        g = Group(name, x, z); g.box("oak", 0, .70, 0, 2.30, .07, .50, cut=.4); g.box("oak", 0, .56, .23, 2.24, .14, .04); g.box("oak", 0, .10, .10, 2.10, .05, .06)
        for sx in (-1, 0, 1): g.box("iron", sx*1.04, 0, 0, .07, .70, .40, grain="y")
        g.box("oak", 0, .38, -.52, 2.30, .06, .30, cut=.4); [g.box("iron", sx*1.04, 0, -.52, .06, .38, .24, grain="y") for sx in (-1, 0, 1)]
        for (dx, kind) in things:
            if kind == "book": g.box("navy", dx, .77, 0, .26, .06, .20, occ=False)
            elif kind == "open": g.box("paperwhite", dx, .77, -.02, .34, .02, .22, occ=False); g.box("wood_dark", dx, .772, -.02, .015, .022, .22, occ=False)
            elif kind == "ink": g.box("iron", dx, .77, .10, .08, .08, .08, occ=False); g.box("cream", dx+.03, .84, .10, .02, .16, .02, occ=False)
            elif kind == "pile": [g.box(c, dx+.02*(k % 2), .77+k*.05, 0, .24, .05, .18, occ=False) for k, c in enumerate(("wine", "gold", "green"))]
        g.solid(0, -.20, 2.24, .90)
    desk("Desk_a", 2.42, 3.55, [(-.7, "open"), (-.3, "ink"), (.5, "book")]); desk("Desk_b", 7.72, 3.35, [(-.6, "pile"), (.2, "open"), (.7, "ink")])
    desk("Desk_c", 2.42, 1.75, [(-.5, "pile"), (.45, "open")]); desk("Desk_d", 7.72, 1.75, [(-.7, "book"), (.1, "ink"), (.6, "open")])
    # the orrery, for scale
    g = Group("Orrery", 9.15, 5.95); g.box("walnut", 0, 0, 0, .86, .10, .86); g.box("walnut", 0, .10, 0, .30, .62, .30, grain="y"); g.box("walnut", 0, .72, 0, .74, .07, .74); g.box("brass", 0, .79, 0, .06, .72, .06, grain="y"); art(g, "globe2", 0, 1.38, 0, .9)
    for (r_, a, y, reg, sc) in ((.48, .5, 1.18, "globe0", .8), (.74, 2.5, 1.32, "globe1", .75), (.98, 4.2, 1.06, "globe0", 1.0)):
        x, z = r_*math.cos(a), r_*.6*math.sin(a)
        for k in range(8): g.box("brass", x*(k+.5)/8, y, z*(k+.5)/8, abs(x)/8+.03, .035, abs(z)/8+.03, occ=False)
        g.box("brass", x, y, z, .03, .14, .03, occ=False); art(g, reg, x, y+.12, z, sc)
    for k in range(28): a = 2*math.pi*k/28; g.box("brass", .62*math.cos(a), .80, .40*math.sin(a), .10, .03, .08, occ=False)
    g.solid(0, 0, .84, .84)
    K.bookcase("Shelves_back", 8.62, 7.22, 2.2, 3.05, shelves=5); K.bookcase("Shelves_right", 10.22, 3.6, 2.4, 2.6, 1, shelves=4); K.bookcase("Shelves_left", -.22, 4.1, 2.6, 2.6, 3, shelves=4)
    g = Group("Bust", 3.62, 6.80); g.box("stone", 0, 0, 0, .44, .86, .40, grain="y"); g.box("stone", 0, .86, 0, .50, .07, .46); art(g, "bust", 0, .93, 0, .9); g.solid(0, 0, .46, .42)
    g = Group("Globe", 6.70, 6.78); g.box("walnut", 0, 0, 0, .46, .07, .46); g.box("walnut", 0, .07, 0, .08, .50, .08, grain="y"); g.box("brass", 0, .56, 0, .56, .04, .40, occ=False); art(g, "globe0", 0, .50, -.05, 1.25); g.solid(0, 0, .44, .44)
    g = Group("SideTable", .45, 1.15); g.box("walnut", 0, .62, 0, .62, .06, .62); g.box("walnut", 0, 0, 0, .10, .62, .10, grain="y"); g.box("walnut", 0, 0, 0, .40, .05, .40); g.box("wine", 0, .68, 0, .30, .07, .24, occ=False); g.box("green", .02, .75, .01, .26, .06, .22, occ=False); g.solid(0, 0, .58, .58)
    return look([.22, .27, .42], [.16, .20, .32], [.10, .11, .18], [.05, .07, .14], 13, 30, [.52, .68, 1.0], .85, [48, 148, 0], [
        lamp("Moon", 1.6, 2.7, 6.3, (.50, .70, 1), 7.0, 8, True, "Daylight"), lamp("Moon_floor", 3.4, 1.8, 3.6, (.50, .68, 1), 2.6, 5), lamp("Candle", 5.34, 2.0, 5.40, (1, .62, .28), 3.6, 3.9, True, "Candle"),
        lamp("Board", 5.0, 3.1, 6.2, (.74, .84, 1), 2.4, 4), lamp("Brass", 8.9, 2.6, 5.0, (.62, .76, 1), 2.6, 4.5), lamp("Front", 5, 3.0, -.4, (.60, .74, 1), 3.2, 8), lamp("Right", 8.2, 2.6, 2.4, (.56, .70, 1), 1.8, 4.5)], .75,
        contrast=9, saturation=-2, bloom=1.4, vignette=.30, shadow_tint=(.44, .48, .60), light_tint=(.52, .51, .48), strips=strips,
        shafts=[shaft(.60, 1.10, 3.5, 2.2, 3.1, 3.0, .30), shaft(1.16, 1.60, 3.5, 3.3, 4.2, 3.0, .30), shaft(1.66, 2.12, 3.5, 4.4, 5.3, 3.0, .24)],
        pools=[pool([2.4, .02, 2.55, 5.5, .02, 2.55, 3.7, .02, 5.4, 1.5, .02, 5.4], .16, 3, 5)])

ROOMS = dict(hall=hall, greenhouse=greenhouse, backstage=backstage, workshop=workshop, lecture=lecture)
if __name__ == "__main__":
    wanted = sys.argv[1:] or list(ROOMS); C.everything()
    for name in wanted:
        C.begin(); K.R.seed(7); L = ROOMS[name](); K.bake(name, WALLS if name != "greenhouse" else ((1, 0.0),), look=L)
