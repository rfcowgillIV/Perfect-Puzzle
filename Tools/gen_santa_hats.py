#!/usr/bin/env python3
"""
Christmas morning, and everybody has been given one.

Puts a hat on each of the cast's sixteen drawings and saves them as
cast_xmas_<who>_<row>_<col>.png. It goes on over whatever they were wearing,
so it has to be told how low each of them wears it and how wide their head is.

    python3 Tools/gen_santa_hats.py
"""
from pathlib import Path
from PIL import Image
OUT = Path(__file__).resolve().parent.parent/"Assets/_Project/Art/Rooms/Cast"
RED = [(96, 14, 26), (156, 24, 34), (206, 44, 46), (236, 92, 78)]; FUR = [(150, 148, 166), (206, 206, 216), (240, 240, 244), (255, 255, 255)]; INK = (34, 18, 26)
# brim row, left and right edge of the brim, for facing us / left / right / away
WEARS = dict(gola=(7, (8, 23), (9, 22), (9, 22)), captain=(6, (9, 22), (9, 21), (10, 22)), clue=(6, (9, 22), (8, 22), (9, 23)), clue_ette=(6, (9, 22), (9, 22), (9, 22)),
             misdirection=(6, (9, 21), (9, 22), (9, 22)), dial=(7, (9, 22), (8, 22), (9, 23)), aha=(7, (9, 22), (9, 22), (9, 22)))

def wear(im, who, row, down):
    im = im.convert("RGBA").copy(); p = im.load(); b, front, left, right = WEARS[who]; b += down; x0, x1 = {0: front, 1: left, 2: right, 3: front}[row]
    lean = -1 if row in (2, 3) else 1                                            # the end of it falls behind him, or to his left
    for y in range(0, b+2):                                                      # off with the old one
        for x in range(32):
            if y < b+1 and not keep(who, row, x): p[x, y] = (0, 0, 0, 0)
    w = x1-x0+1; mid = (x0+x1)/2; tall = b-1
    def dot(x, y, c):
        if 0 <= x < 32 and 0 <= y < 40: p[x, y] = (*c, 255)
    spans = []
    for k in range(tall):                                                        # the cone, leaning more as it goes up
        t = k/max(1, tall-1); half = (w/2-1)*(1-t**1.25*.72); cx = mid+lean*(t**1.7)*5.0; y = b-1-k; spans.append((y, int(round(cx-half)), int(round(cx+half))))
    for y, a, c in spans:
        for x in range(a, c+1): q = (x-a)/max(1, c-a); dot(x, y, RED[3] if q < .16 else RED[2] if q < .62 else RED[1] if q < .9 else RED[0])
        dot(a-1, y, INK); dot(c+1, y, INK)
    y, a, c = spans[-1]
    for x in range(a, c+1): dot(x, y-1, INK)
    end = c+1 if lean > 0 else a-1                                               # it flops over, with a bobble on it
    for k in range(4): dot(end+lean*(k//2), y+k, RED[1]); dot(end+lean*(k//2+1), y+k, RED[0] if k else INK)
    bx, by = end+lean*2, y+5
    for dy in range(-2, 3):
        for dx in range(-2, 3):
            if abs(dx)+abs(dy) < 4: dot(bx+dx, by+dy, FUR[3] if dx+dy < -1 else FUR[2] if dx+dy < 2 else FUR[1])
    for x in range(x0-1, x1+2):                                                  # fur, two and a bit rows of it
        edge = x in (x0-1, x1+1); dot(x, b, FUR[2 if not edge else 1] if x % 3 else FUR[3]); dot(x, b+1, FUR[1 if edge else 3 if x % 4 else 2]); dot(x, b+2, FUR[1] if (x % 3) else FUR[0]) if not edge else None
    return im

def keep(who, row, x):
    """What is up there that is not a hat: a flag, a measuring rule, a magnifying glass."""
    if who == "gola": return x >= 25 if row == 0 else x <= 6 if row == 1 else x >= 25 if row == 2 else x <= 6
    if who == "captain": return x >= 25 if row == 0 else x <= 8 if row == 1 else x >= 24 if row == 2 else x <= 6
    return False

if __name__ == "__main__":
    sheet = Image.new("RGB", (16*100, len(WEARS)*124), (70, 72, 90))
    for i, who in enumerate(WEARS):
        for r in range(4):
            for f in range(4):
                im = Image.open(OUT/f"cast_{who}_{r}_{f}.png")
                out = wear(im, who, r, 1 if f in (1, 3) else 0); out.save(OUT/f"cast_xmas_{who}_{r}_{f}.png"); big = out.resize((96, 120), 0); sheet.paste(big, ((r*4+f)*100, i*124), big)
    sheet.save("/tmp/hats.png")
