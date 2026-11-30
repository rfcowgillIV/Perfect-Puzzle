#!/usr/bin/env python3
"""
Generates Madame Misdirection's walk sheet.

She personifies the fourth ingredient: misdirection that plays fair. Everyone
else in the cast is a rectangle - shoulders, body, two legs - so she is a
TRIANGLE. A flared gown reads as a different kind of person at a glance, which
matters more than palette now that five characters share one room's worth of
pixels.

Black and gold, which nothing else uses: Gola is red, the Captain navy, Clue
green, Clue-ette plum, the detective purple and brown. Her fan is the prop,
and it is the right one - she fans herself in her own dialogue, and a fan is
a thing you hide behind.

Same layout as the other sheets: 16x16 cells, 1px gaps -> 67x67, rows are
0 down, 1 left, 2 right, 3 up, four frames each.

    python3 Tools/gen_misdirection.py
"""
from PIL import Image

CELL, GAP, COLS = 16, 1, 4
SIZE = CELL * COLS + GAP * (COLS - 1)

OUTLINE = (24, 20, 28, 255)
GOWN    = (38, 32, 44, 255)      # near-black, faintly violet
GOWN_HI = (62, 52, 72, 255)
GOLD    = (214, 174, 84, 255)
GOLD_HI = (238, 206, 132, 255)
SKIN    = (238, 198, 160, 255)
SKIN_SH = (204, 160, 122, 255)
HAIR    = (152, 44, 52, 255)     # deep red, nobody else has it


def hline(px, x0, x1, y, c):
    for x in range(x0, x1 + 1):
        if 0 <= x < CELL and 0 <= y < CELL:
            px[x, y] = c


def dot(px, x, y, c):
    if 0 <= x < CELL and 0 <= y < CELL:
        px[x, y] = c


def fan(px, top):
    """Held out to her left, half open. Gold, so it catches the eye first."""
    dot(px, 3, top + 3, GOLD)          # the pivot, by her hand
    hline(px, 2, 3, top + 2, GOLD)
    hline(px, 1, 3, top + 1, GOLD_HI)
    hline(px, 1, 3, top, GOLD)
    dot(px, 2, top - 1, GOLD_HI)


def body(px, dy, facing, step):
    """
    The gown widens every row, so her outline is a triangle however she turns.
    The hem sits on the floor and does not bob - a gown that bounces reads as a
    person hopping, which is not the impression she is going for.
    """
    # --- hair, piled high ---
    hline(px, 6, 9, 1 + dy, HAIR)
    hline(px, 5, 10, 2 + dy, HAIR)

    # --- face ---
    for y in (3, 4):
        hline(px, 6, 9, y + dy, SKIN)
    dot(px, 5, 3 + dy, HAIR)
    dot(px, 10, 3 + dy, HAIR)

    if facing == "down":
        dot(px, 7, 3 + dy, OUTLINE)
        dot(px, 9, 3 + dy, OUTLINE)
        dot(px, 8, 4 + dy, SKIN_SH)
    elif facing == "right":
        dot(px, 10, 3 + dy, SKIN)       # nose
        dot(px, 9, 3 + dy, OUTLINE)
        dot(px, 5, 3 + dy, SKIN_SH)
    # 'up' is the back of her hair

    # --- collar: a gold choker, the only bright thing at the top ---
    hline(px, 6, 9, 5 + dy, GOLD)

    # --- gown: each row one wider than the last ---
    hline(px, 6, 9, 6 + dy, GOWN_HI)
    hline(px, 5, 10, 7 + dy, GOWN)
    hline(px, 5, 10, 8 + dy, GOWN)
    hline(px, 4, 11, 9 + dy, GOWN)
    if facing == "down":
        dot(px, 8, 8 + dy, GOLD)        # a single gold stud down the front
    hline(px, 4, 11, 10 + dy, GOWN_HI)

    # --- hem: fixed, never bobs ---
    hline(px, 3, 12, 11, GOWN)
    hline(px, 3, 12, 12, GOWN)
    hline(px, 2, 13, 13, GOWN_HI)
    # The walk shows in the hem's trailing edge rather than in legs.
    hline(px, 2 + max(0, step), 13 + min(0, step), 14, OUTLINE)


def make(facing, step, dy, mirror):
    img = Image.new("RGBA", (CELL, CELL), (0, 0, 0, 0))
    px = img.load()
    fan(px, 5 + dy)
    body(px, dy, facing, step)
    return img.transpose(Image.FLIP_LEFT_RIGHT) if mirror else img


# A smaller bob than the others: she glides rather than walks.
WALK = ((0, 0), (-1, 0), (0, -1), (1, 0))

sheet = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
for row, facing, mirror in ((0, "down", False), (1, "right", True),
                            (2, "right", False), (3, "up", False)):
    for col, (step, dy) in enumerate(WALK):
        sheet.paste(make(facing, step, dy, mirror), (col * (CELL + GAP), row * (CELL + GAP)))

out = "../Assets/_Project/Art/Characters/misdirection_walk.png"
sheet.save(out)
print(f"wrote {out}  {sheet.size[0]}x{sheet.size[1]}")
