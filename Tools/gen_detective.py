#!/usr/bin/env python3
"""
Generates the detective's walk sheet.

He is the player, so he is on screen more than anyone, and his face was the
weakest in the cast. The original had room for only THREE face rows - a band
of skin, a row with two eyes, and a three-pixel chin - which left the eyes
sitting one pixel from the outline with nothing underneath to anchor them.
At size that reads as two dark marks near the edges of a blank oval rather
than as a face. Gola works because his moustache gives the lower face
something to be; the detective had nothing there at all.

The fix is a row of headroom, taken by moving the hat up one line. Four face
rows is enough for the four things a face needs at this size:

    brow    a band of shadow where the hat brim falls
    eyes    with skin on both sides, so they read as eyes and not as edges
    nose    a single shadow pixel, which is all a nose can be here
    mouth   two pixels, which is all a mouth needs

Everything from the collar down is pixel-for-pixel what it was. The body was
not the problem and changing it would have made this hard to judge.

He is also the only character who had no generator - a committed PNG with no
source, which is exactly the thing this project does not do anywhere else.
Now he has one.

Written as string art on purpose. Face work is a matter of single pixels, and
a grid you can read in the diff is worth more than clever drawing code.

Same layout as the other sheets: 16x16 cells, 1px gaps -> 67x67, rows are
0 down, 1 left, 2 right, 3 up, four frames each.

    python3 Tools/gen_detective.py
"""
from PIL import Image

CELL, GAP, COLS = 16, 1, 4
SIZE = CELL * COLS + GAP * (COLS - 1)

PALETTE = {
    "a": (28, 24, 34, 255),     # outline
    "b": (104, 94, 138, 255),   # coat
    "i": (74, 66, 104, 255),    # coat shadow, at the shoulders
    "c": (74, 52, 40, 255),     # hat crown and hair
    "e": (96, 68, 50, 255),     # hat brim, lighter so the brim reads
    "d": (235, 190, 152, 255),  # skin
    "s": (205, 160, 124, 255),  # skin shadow - NEW: brow and nose
    "m": (138, 94, 82, 255),    # mouth - NEW
    "j": (44, 36, 48, 255),     # eye
    "h": (226, 222, 212, 255),  # collar
    "f": (62, 54, 50, 255),     # trousers
    "g": (42, 36, 34, 255),     # shoes
    ".": (0, 0, 0, 0),
}

# Rows 0-7: head and collar. Rows 8-15 come from BODY below.
HEAD = {
    # Column positions are copied from the original sprite, not re-invented.
    # A first pass drew this head one pixel left of where it belongs and the
    # whole character looked subtly wrong without it being obvious why - the
    # face was off-centre over the coat. Skull x5-10, brim x4-11, to match.
    "down": [
        ".....aaaaaa.....",
        "....acccccca....",
        "...aeeeeeeeea...",
        "....assssssa....",   # brow: the brim's shadow across the forehead
        "....adjddjda....",   # eyes, with skin either side of each
        "....addsddda....",   # nose
        ".....admmda.....",   # mouth
        "....ahhhha......",
    ],
    "right": [
        "....aaaaaa......",
        "...acccccca.....",
        "..aeeeeeeeeea...",
        "...asssssa......",
        "...adddjda......",   # one eye; he is in profile
        "...addddsa......",   # the nose sits on the leading edge
        "....admda.......",
        "....ahha........",
    ],
    "up": [
        ".....aaaaaa.....",
        "....acccccca....",
        "...aeeeeeeeea...",
        "....acccccca....",   # the back of his head is hair, not face
        "....acccccca....",
        "....acccccca....",
        ".....accca......",
        "....ahhhha......",
    ],
}

BODY = {
    "down": [
        "...abbbbbbba....",
        "..aibbbbbbbia...",
        "..abbbbbbbbba...",
        "...abbbbbbba....",
    ],
    "right": [
        "...abbbba.......",
        "..aibbbbba......",
        "..abbbbbba......",
        "...abbbba.......",
    ],
}
BODY["up"] = BODY["down"]

# Legs, rows 12-15. A foot "lifts" by losing its bottom row - the same trick
# the original used, and the only thing that moved between frames.
LEGS = {
    "down": {
        "both":  ["...affa.affa....", "...affa.affa....",
                  "...agga.agga....", "....aa...aa....."],
        "left":  ["...affa.affa....", "...affa.affa....",
                  "....aa..agga....", ".........aa....."],
        "right": ["...affa.affa....", "...affa.affa....",
                  "...agga..aa.....", "....aa.........."],
    },
    "right": {
        "both":  ["...affffa.......", "...affffa.......",
                  "...agggga.......", "....aaaa........"],
        "left":  ["...affffa.......", "...affffa.......",
                  "...agggga.......", "....aa.........."],
        "right": ["...affffa.......", "...affffa.......",
                  "...agggga.......", "......aa........"],
    },
}
LEGS["up"] = LEGS["down"]

STEP = ("both", "right", "both", "left")


def draw(rows):
    img = Image.new("RGBA", (CELL, CELL), (0, 0, 0, 0))
    px = img.load()
    for y, row in enumerate(rows):
        assert len(row) == CELL, f"row {y} is {len(row)} wide, not {CELL}"
        for x, ch in enumerate(row):
            px[x, y] = PALETTE[ch]
    return img


def make(facing, frame, mirror):
    rows = HEAD[facing] + BODY[facing] + LEGS[facing][STEP[frame]]
    assert len(rows) == CELL, f"{facing} frame {frame} is {len(rows)} rows"
    img = draw(rows)
    return img.transpose(Image.FLIP_LEFT_RIGHT) if mirror else img


sheet = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
for row, facing, mirror in ((0, "down", False), (1, "right", True),
                            (2, "right", False), (3, "up", False)):
    for col in range(COLS):
        sheet.paste(make(facing, col, mirror), (col * (CELL + GAP), row * (CELL + GAP)))

out = "Assets/_Project/Art/Characters/detective_walk.png"
sheet.save(out)
print(f"wrote {out}  {sheet.size[0]}x{sheet.size[1]}")
