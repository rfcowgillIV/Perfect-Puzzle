#!/usr/bin/env python3
"""
Cuts the jigsaw on the table, and draws the little piece that counts them.

The picture is the last card, with the four of them on it, brought down to
320 by 240 from a screenshot of the game. Four across and three down.
Every edge inside it has a tab one way or the other, so no piece could go in
two places, and each is saved with its tabs on.

    python3 Tools/gen_jigsaw.py <still.png>      (once; the cut-down picture is kept)
    python3 Tools/gen_jigsaw.py
"""
import math, random, sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageFilter
ROOT = Path(__file__).resolve().parent.parent; UI = ROOT/"Assets/_Project/Art/Jigsaw"; KEPT = ROOT/"Tools/jigsaw_picture.png"
AC, DN, C, T = 4, 3, 80, 20                                                     # cells, their size, and how far a tab sticks out
LOOSE = [(1, 0), (2, 0), (0, 1), (1, 1), (3, 1), (1, 2), (2, 2)]                 # the seven that are missing: the corners are done, and one in the middle

def picture(still):
    """The last card, 1600 by 900, from under the words down to the top of the button."""
    im = Image.open(still).convert("RGB").crop((448, 227, 1232, 815)).resize((AC*C, DN*C), Image.BOX); im.save(KEPT)

def tab(u, v):
    """Is this point, u along an edge from its middle and v outward from it, inside the tab?"""
    neck = (np.abs(u) < 6-1.2*np.sin(np.clip(v/9, 0, 1)*math.pi)) & (v >= -1) & (v < 9); head = (u/10.2)**2+((v-11.2)/7.6)**2 < 1; return neck | head

def mask(c, r, side):
    """side(c, r, which) is +1 for a tab, -1 for a socket and 0 for the outside of the puzzle."""
    n = C+2*T; yy, xx = np.mgrid[0:n, 0:n]+.5; x, y = xx-T, yy-T; m = (x >= 0) & (x < C) & (y >= 0) & (y < C); h = C/2
    for which, u, v in (("up", x-h, -y), ("down", x-h, y-C), ("left", y-h, -x), ("right", y-h, x-C)):
        s = side(c, r, which)
        if s > 0: m |= tab(u, v)
        if s < 0: m &= ~tab(u, -v)
    return m

if __name__ == "__main__":
    if len(sys.argv) > 1: picture(sys.argv[1])
    UI.mkdir(parents=True, exist_ok=True); pic = np.array(Image.open(KEPT).convert("RGB")); q = random.Random(12)
    across = {(c, r): q.choice((-1, 1)) for r in range(DN) for c in range(AC-1)}; down = {(c, r): q.choice((-1, 1)) for r in range(DN-1) for c in range(AC)}
    def side(c, r, w):
        if w == "right": return across.get((c, r), 0)
        if w == "left": return -across.get((c-1, r), 0)
        if w == "down": return down.get((c, r), 0)
        return -down.get((c, r-1), 0)
    big = np.pad(pic, ((T, T), (T, T), (0, 0)), mode="edge"); n = C+2*T; seams = np.zeros((DN*C+2*T, AC*C+2*T), bool)
    for r in range(DN):
        for c in range(AC):
            m = mask(c, r, side); a = big[r*C:r*C+n, c*C:c*C+n].astype(float)
            up = m & ~np.roll(m, 1, 0) | m & ~np.roll(m, 1, 1); lo = m & ~np.roll(m, -1, 0) | m & ~np.roll(m, -1, 1)      # a lit edge and a dark one, so it is card and not paper
            a[up] = np.clip(a[up]*1.25+26, 0, 255); a[lo & ~up] *= .55; seams[r*C:r*C+n, c*C:c*C+n] |= lo
            Image.fromarray(np.dstack([a.astype(np.uint8), m.astype(np.uint8)*255])).save(UI/f"piece_{c}_{r}.png")
    Image.fromarray(pic).save(UI/"picture.png")
    # the board: the picture's shape in dark felt, with every missing piece's outline just about visible
    f = np.zeros((DN*C, AC*C, 3), np.uint8); k = np.random.default_rng(3).random((DN*C, AC*C)); f[:] = (30, 34, 48); f[k > .72] = (34, 39, 55); f[k > .94] = (26, 30, 42); s = seams[T:-T, T:-T]; f[s] = (52, 58, 78); Image.fromarray(f).save(UI/"board.png")
    # the counter: one plain piece, sixteen square, and the same with nothing in it
    P = ["................", "......####......", ".....######.....", ".....######.....", "..############..", "..############..", "..##############", "..##############", "..##############", "..##############", "..############..", "..#####..#####..", "..####....####..", "..####....####..", "..#####..#####..", "................"]
    m = np.array([[ch == "#" for ch in row] for row in P]); o = m.copy()
    for ax in (0, 1):
        for d in (-1, 1): o |= np.roll(m, d, ax)
    a = np.zeros((16, 16, 4), np.uint8); a[o] = (58, 34, 14, 255); yy, xx = np.mgrid[0:16, 0:16]; a[m] = (232, 172, 62, 255); a[m & (xx+yy < 13)] = (250, 208, 104, 255); a[m & (xx+yy > 21)] = (190, 128, 40, 255)
    Image.fromarray(a).save(UI/"counter.png"); w = np.zeros((16, 16, 4), np.uint8); w[o] = (255, 255, 255, 255); Image.fromarray(w).save(UI/"counter_gap.png")
    # and one to float up when it turns up, at the size a character is drawn
    c_ = Image.fromarray(a).resize((16, 16), 0); g = Image.new("RGBA", (32, 40)); g.paste(c_, (8, 12)); g.save(ROOT/"Assets/_Project/Art/Rooms/Cast/cast_fx_piece.png")
    # a stick, with a knot in it and the bark coming off one end
    g = np.zeros((40, 32, 4), np.uint8); BARK = ((58, 36, 26), (96, 62, 40), (134, 90, 56), (176, 128, 84))
    for x in range(5, 27):
        y = 20+(x > 11)+(x > 20); g[y-2, x] = g[y+2, x] = (*BARK[0], 255); g[y-1, x] = (*BARK[3 if x % 5 else 2], 255); g[y, x] = (*BARK[2 if x % 7 else 1], 255); g[y+1, x] = (*BARK[1], 255)
    g[18:23, 4] = g[20:25, 27] = (*BARK[0], 255); g[19:22, 5] = (214, 176, 126, 255); g[15:20, 17] = (*BARK[1], 255); g[14, 17] = g[15:19, 16] = g[15:19, 18] = (*BARK[0], 255); Image.fromarray(g).save(ROOT/"Assets/_Project/Art/Rooms/Cast/cast_fx_stick.png")
    # his handwriting, folded once
    note = np.zeros((32, 32, 4), np.uint8); note[5:28, 6:26] = (244, 232, 204, 255); note[5:28, 25] = note[27, 6:26] = (196, 176, 136, 255); note[5, 6:26] = (255, 250, 232, 255); note[16, 6:25] = (226, 208, 172, 255)
    for y, x1 in ((9, 21), (11, 23), (13, 18), (18, 22), (20, 20), (22, 23)): note[y, 9:x1:1] = (88, 72, 110, 255); note[y, 9+(y % 5):x1:4] = (244, 232, 204, 255)
    note[24:26, 18:21] = (150, 42, 52, 255); Image.fromarray(note).save(ROOT/"Assets/_Project/Art/Rooms/HouseCases/clue_note_his.png"); Image.fromarray(note[4:29, 5:27]).save(UI/"note.png")
    # finished, and lying on the table at home: 64 pixels to a unit, on a cloth
    d = np.zeros((60, 116, 3), np.uint8); k = np.random.default_rng(5).random((60, 116)); d[:] = (52, 64, 58); d[k > .8] = (58, 72, 64); d[k > .95] = (44, 54, 50); d[[1, 58]] = d[:, [1, 114]] = (120, 104, 62)
    d[5:57, 24:94] = (28, 32, 30); d[3:55, 22:92] = np.array(Image.fromarray(pic).resize((70, 52), Image.BOX)); Image.fromarray(d).save(UI/"table_done.png")
    # the letter: a sheet of cream card with a printed edge and holly in two corners, cut in nine
    q2 = np.random.default_rng(8); L = 64; v = np.zeros((L, L, 4), np.uint8); v[:] = (246, 236, 212, 255); v[q2.random((L, L)) > .93] = (240, 228, 200, 255)
    v[[0, L-1]] = v[:, [0, L-1]] = (120, 92, 60, 255); v[1, 1:-1] = v[1:-1, 1] = (255, 250, 234, 255); v[L-2, 1:-1] = v[1:-1, L-2] = (214, 194, 156, 255)
    for i, c_ in ((4, (170, 52, 56, 255)), (6, (70, 112, 74, 255))): v[i, i:L-i] = v[L-1-i, i:L-i] = v[i:L-i, i] = v[i:L-i, L-1-i] = c_
    H = [".gg...gg..", "gGGg.gGGg.", "gGGGgGGGGg", ".gGGrRGGg.", "..gRrrrg..", ".gGrrRGGg.", "gGGGgrGGGg", "gGGg.gGGGg", ".gg...ggg."]
    ink = {"g": (38, 74, 48, 255), "G": (78, 134, 82, 255), "r": (188, 48, 52, 255), "R": (236, 104, 96, 255)}
    for y0, x0, flip in ((1, 1, 1), (L-10, L-11, -1)):
        for y, row in enumerate(H):
            for x, ch in enumerate(row[::flip]):
                if ch in ink: v[y0+y, x0+x] = ink[ch]
    Image.fromarray(v).save(UI/"letter_paper.png")
    # and signed by the other two
    BIG = ["...##.##...", "...##.##...", "##.##.##.##", "##.......##", "##..###..##", "...#####...", "..#######..", "..#######..", "..###.###.."]; SMALL = ["..#.#..", "#.#.#.#", "#.....#", "..###..", ".#####.", ".##.##."]
    w2 = np.zeros((16, 26, 4), np.uint8)
    for art_, y0, x0 in ((BIG, 5, 15), (SMALL, 1, 1), (SMALL, 9, 5)):
        for y, row in enumerate(art_):
            for x, ch in enumerate(row):
                if ch == "#": w2[y0+y, x0+x] = (122, 88, 62, 255)
    Image.fromarray(w2).save(UI/"paws.png")
    sheet = Image.new("RGB", (AC*110+340, DN*110+10), (60, 62, 80)); sheet.paste(Image.fromarray(f), (AC*110+10, 5))
    for r in range(DN):
        for c in range(AC): p = Image.open(UI/f"piece_{c}_{r}.png").resize((100, 100)); sheet.paste(p, (c*110+5, r*110+5), p)
    sheet.resize((sheet.width*2, sheet.height*2), 0).save("/tmp/jig.png"); print("cut", AC*DN, "pieces; loose:", LOOSE)
