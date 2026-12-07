#!/usr/bin/env python3
"""
Generates Professor Aha's walk sheet.

Aha personifies the sixth and last thing the game has to say: the moment a
puzzle comes together. In Case 6 he is the one who judges the puzzle the
PLAYER builds, by running the game's real validator on it and reading its
objections aloud. "Aha" is the sound he makes when the validator returns an
empty list.

Silhouette first, as always. Every other character is a rectangle, a
triangle or a circle:

    detective   upright rectangle
    Gola        short rectangle, gold flag
    Captain     tall rectangle, measuring rule
    Clue twins  matched rectangles, different coats
    Madame      triangle, flared gown
    Dial        circle
    Aha         STARBURST - hair twice the width of the body

Nothing else in the cast is wider at the top than the bottom, and nothing
else has a spiky edge. At sixteen pixels that reads before any detail does,
which is the whole job. The shape is also the idea: a thought arriving.

Olive and chalk-white, which no other character uses - Gola is red, the
Captain navy, Clue green, Clue-ette plum, Madame black and gold, Dial teal
and brass, the detective purple and brown.

Same layout as the other sheets: 16x16 cells, 1px gaps -> 67x67, rows are
0 down, 1 left, 2 right, 3 up, four frames each.

Row 0 of every cell is deliberately empty. The walk bobs the body up a
pixel on two frames in four, and a sprite drawn from row 0 loses its top
row on those frames - which is what made Dial's head look like it was not
quite there. Leave headroom in anything that bobs.

    python3 Tools/gen_aha.py
"""
from PIL import Image

CELL, GAP, COLS = 16, 1, 4
SIZE = CELL * COLS + GAP * (COLS - 1)

PALETTE = {
    ".": (0, 0, 0, 0),
    "w": (238, 234, 226, 255),   # chalk-white hair
    "v": (188, 184, 178, 255),   # hair in shadow
    "s": (238, 206, 170, 255),   # skin
    "h": (203, 166, 130, 255),   # skin shadow
    "j": (30, 26, 34, 255),      # eyes
    "m": (150, 100, 88, 255),    # mouth
    "f": (232, 230, 224, 255),   # shirt
    "c": (92, 96, 66, 255),      # olive coat
    "d": (120, 124, 88, 255),    # coat highlight
    "o": (36, 32, 28, 255),      # shoes
}

# Rows 0-12. Legs are drawn underneath, procedurally, so they can step.
#
# The spikes on row 1 are deliberately uneven. Evenly spaced ones read as
# battlements - the first pass gave him a crown, or possibly a judge's wig,
# which is funny given what he does in Case 6 but is not hair. Hair is
# irregular or it is a hat.
#
# The second pass widened it instead, which just made a wider hat - a flat
# horizontal slab reads as a brim however ragged you make its top edge.
# What actually says "wild hair" at this size is TUFTS AT EAR LEVEL,
# sticking out past the face with a gap of background between them and the
# mass. Width at the top is a hat; width beside the face is hair.
#
# The face follows the rules Dial's redraw arrived at the hard way: three
# rows of face, six pixels wide, eyes three apart on their own row and the
# mouth on its own row with clear skin between. Dark marks merge if they
# touch.
BODY = {
    "down": [
        "................",
        "...w.w..w.w.....",
        "..wwwwwwwww.....",
        ".wwwwwwwwwwww...",
        ".wwvssssssvww...",
        ".w.vsjssjsv.w...",
        "....ssssss......",
        "....ssmmss......",
        "....cffffc......",
        "....cccccc......",
        "....cdddcc......",
        "....cccccc......",
        "....cccccc......",
    ],
    "right": [
        "................",
        "...w.w..w.w.....",
        "..wwwwwwwww.....",
        ".wwwwwwwwwwww...",
        ".wwvssssssvww...",
        ".w.vssssjssh....",
        "....ssssssh.....",
        "....sssmms......",
        "....cffffc......",
        "....cccccc......",
        "....cdddcc......",
        "....cccccc......",
        "....cccccc......",
    ],
    # Seen from behind: all hair, no face. The burst is the same, which is
    # the point - you know who it is from any angle.
    "up": [
        "................",
        "...w.w..w.w.....",
        "..wwwwwwwww.....",
        ".wwwwwwwwwwww...",
        ".wwwwwwwwwwww...",
        ".w.vvvvvvvv.w...",
        "....vvvvvv......",
        "....vvvvvv......",
        "....cffffc......",
        "....cccccc......",
        "....cccccc......",
        "....cccccc......",
        "....cccccc......",
    ],
}


def draw(px, rows, dy):
    for y, row in enumerate(rows):
        for x, ch in enumerate(row):
            colour = PALETTE[ch]
            if colour[3] == 0:
                continue
            ty = y + dy
            if 0 <= ty < CELL:
                px[x, ty] = colour


def legs(px, step):
    """Planted while the body bobs, so he walks rather than hovers."""
    for x in (4, 5):
        px[x, 13] = PALETTE["c"]
        px[x, 14 + max(0, step)] = PALETTE["o"]
    for x in (8, 9):
        px[x, 13] = PALETTE["c"]
        px[x, 14 - min(0, step)] = PALETTE["o"]


def make(facing, step, dy, mirror):
    img = Image.new("RGBA", (CELL, CELL), (0, 0, 0, 0))
    px = img.load()
    draw(px, BODY[facing], dy)
    legs(px, step)
    return img.transpose(Image.FLIP_LEFT_RIGHT) if mirror else img


WALK = ((0, 0), (1, -1), (0, 0), (-1, -1))

sheet = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
for row, facing, mirror in ((0, "down", False), (1, "right", True),
                            (2, "right", False), (3, "up", False)):
    for col, (step, dy) in enumerate(WALK):
        sheet.paste(make(facing, step, dy, mirror),
                    (col * (CELL + GAP), row * (CELL + GAP)))

out = "Assets/_Project/Art/Characters/aha_walk.png"
sheet.save(out)
print(f"wrote {out}  {sheet.size[0]}x{sheet.size[1]}")
