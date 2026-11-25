#!/usr/bin/env python3
"""
Generates Clue and Clue-ette, the witnesses of Case 3.

They personify the third ingredient: clues that connect and can be found. They
are drawn as a matched pair - same build, same magnifying glass, different
coat - because the player should read them as two of a kind who each hold half
of what is known. That is the opposite of Gola and the Captain, who are built
to be told apart at a glance.

Mid-height: taller than Gola, shorter than the Captain, so the four of them
form a readable range rather than two sizes.

Same layout as the other sheets: 16x16 cells, 1px gaps -> 67x67, rows are
0 down, 1 left, 2 right, 3 up, four frames each.

    python3 Tools/gen_clue_twins.py
"""
from PIL import Image

CELL, GAP, COLS = 16, 1, 4
SIZE = CELL * COLS + GAP * (COLS - 1)

OUTLINE = (38, 30, 34, 255)
SKIN    = (236, 190, 148, 255)
SKIN_SH = (200, 150, 110, 255)
BOOT    = (48, 38, 40, 255)
GLASS   = (176, 220, 232, 255)   # the lens
RIM     = (206, 170, 90, 255)    # brass rim and handle

CAST = {
    "clue": {
        "coat":  (74, 124, 82, 255),
        "coat_hi": (104, 158, 110, 255),
        "hair": (96, 66, 44, 255),
    },
    "clue_ette": {
        "coat":  (138, 74, 122, 255),
        "coat_hi": (174, 106, 156, 255),
        "hair": (188, 142, 78, 255),
    },
}


def hline(px, x0, x1, y, c):
    for x in range(x0, x1 + 1):
        if 0 <= x < CELL and 0 <= y < CELL:
            px[x, y] = c


def dot(px, x, y, c):
    if 0 <= x < CELL and 0 <= y < CELL:
        px[x, y] = c


def magnifier(px, top):
    """Held out in front: a two-by-two lens in a brass rim, on a short handle."""
    hline(px, 11, 12, top, RIM)
    dot(px, 10, top + 1, RIM)
    hline(px, 11, 12, top + 1, GLASS)
    dot(px, 13, top + 1, RIM)
    dot(px, 10, top + 2, RIM)
    hline(px, 11, 12, top + 2, GLASS)
    dot(px, 13, top + 2, RIM)
    hline(px, 11, 12, top + 3, RIM)
    dot(px, 12, top + 4, RIM)   # handle
    dot(px, 12, top + 5, RIM)


def body(px, dy, facing, step, pal):
    # --- hair ---
    hline(px, 6, 9, 2 + dy, pal["hair"])
    hline(px, 5, 10, 3 + dy, pal["hair"])

    # --- head ---
    for y in (4, 5):
        hline(px, 6, 9, y + dy, SKIN)
    dot(px, 5, 4 + dy, pal["hair"])
    dot(px, 10, 4 + dy, pal["hair"])

    if facing == "down":
        dot(px, 7, 4 + dy, OUTLINE)
        dot(px, 9, 4 + dy, OUTLINE)
    elif facing == "right":
        dot(px, 10, 4 + dy, SKIN)      # nose
        dot(px, 9, 4 + dy, OUTLINE)
        dot(px, 5, 4 + dy, SKIN_SH)
    # 'up' is the back of the head

    # --- coat ---
    hline(px, 6, 9, 6 + dy, pal["coat_hi"])
    for y in (7, 8, 9, 10):
        hline(px, 5, 10, y + dy, pal["coat"])
    if facing == "down":
        dot(px, 7, 8 + dy, pal["coat_hi"])
        dot(px, 8, 8 + dy, pal["coat_hi"])

    # --- legs: planted, so the bob reads as weight ---
    left_x, right_x = 6 + max(0, -step), 8 + max(0, step)
    for y in (11, 12, 13):
        hline(px, left_x, left_x + 1, y, pal["coat"])
        hline(px, right_x, right_x + 1, y, pal["coat"])
    hline(px, left_x, left_x + 1, 14, BOOT)
    hline(px, right_x, right_x + 1, 14, BOOT)


def make(pal, facing, step, dy, mirror):
    img = Image.new("RGBA", (CELL, CELL), (0, 0, 0, 0))
    px = img.load()
    magnifier(px, 4 + dy)
    body(px, dy, facing, step, pal)
    return img.transpose(Image.FLIP_LEFT_RIGHT) if mirror else img


WALK = ((0, 0), (-1, -1), (0, 0), (1, -1))

for key, pal in CAST.items():
    sheet = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    for row, facing, mirror in ((0, "down", False), (1, "right", True),
                                (2, "right", False), (3, "up", False)):
        for col, (step, dy) in enumerate(WALK):
            sheet.paste(make(pal, facing, step, dy, mirror),
                        (col * (CELL + GAP), row * (CELL + GAP)))
    out = f"../Assets/_Project/Art/Characters/{key}_walk.png"
    sheet.save(out)
    print(f"wrote {out}  {sheet.size[0]}x{sheet.size[1]}")
