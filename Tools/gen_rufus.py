#!/usr/bin/env python3
"""
Generates Rufus's walk sheet. Drawn from a photograph Freddie sent.

Rufus is a jack russell type, and he is drawn as Ollie's opposite on
purpose, because two small dogs in one room at sixteen pixels will read as
the same dog twice unless they disagree about something structural.

They disagree about ears. Ollie's go straight up and are taller than his
skull; Rufus's FOLD, sitting out and down over the side of his head. That
is the only difference that survives at this size and from behind, so it
does the work that colour cannot.

Colour is the second difference and it is nearly as strong: Rufus is
ginger and white against Ollie's white and near-black, so even blurred
into two blobs across a dim room they are not the same blob.

Face: a white blaze straight up the centre, splitting a ginger head - the
photo's most recognisable feature after the ears - and a white muzzle. His
nose is dark and large for his face.

Body: ginger saddle patches over white, white legs, and a tail carried UP
with a ginger tip. Ollie's hangs. One more thing to tell them apart by.

Same scale as Ollie: ten pixels of dog, low in the cell. Same no-bob rule
- the legs walk, the body does not hop.

Layout matches the rest of the cast: 16x16 cells, 1px gaps -> 67x67, rows
0 down, 1 left, 2 right, 3 up, four frames each.

    python3 Tools/gen_rufus.py
"""
from PIL import Image

CELL, GAP, COLS = 16, 1, 4
SIZE = CELL * COLS + GAP * (COLS - 1)

PALETTE = {
    ".": (0, 0, 0, 0),
    "w": (247, 243, 236, 255),  # white coat, lit
    "c": (212, 204, 194, 255),  # white coat, shadow
    "g": (190, 126, 66, 255),   # ginger
    "G": (214, 152, 92, 255),   # ginger, lit
    "d": (142, 90, 48, 255),    # ginger, deep - ear folds and patch edges
    "m": (238, 232, 222, 255),  # muzzle, palest
    "n": (44, 36, 34, 255),     # nose
    "j": (40, 30, 26, 255),     # eye
}

# The fold is drawn as deep ginger OUTSIDE the head silhouette at ear
# height, hanging one row below where a pricked ear would start. Ollie's
# ears live above row 6; Rufus's live at rows 5-8 and stick out sideways.
BODY = {
    "down": [
        "................",
        "................",
        "................",
        "................",
        "....gggggggg....",
        "..ddgggwwgggdd..",
        ".dddggwwwwggddd.",
        ".dddgjgwwgjgddd.",
        "..ddgggwwgggdd..",
        "....ggwwwwgg....",
        "....wwmnnmww....",
        ".....wmnnmw.....",
        "....wwwwww......",
        "....wwwwww......",
        "................",
        "................",
    ],
    # From behind: saddle patches and a tail carried UP with a ginger tip.
    # Ollie's hangs, so even from the back they are not the same dog.
    "up": [
        "................",
        "................",
        "................",
        "................",
        "....gggggggg....",
        "..ddggggggggdd..",
        ".dddggggggggddd.",
        ".dddggggggggddd.",
        "..ddgggggggg.g..",
        "....ggwwgg...w..",
        "....wwggww..w...",
        "....wwggww..w...",
        "....wwwwww......",
        "....wwwwww......",
        "................",
        "................",
    ],
    # Profile. The folded ear is the point of this sprite: a deep-ginger
    # lobe hanging forward of the skull and BELOW the top of the head, which
    # is the one shape Ollie can never make.
    "right": [
        "................",
        "................",
        "................",
        "..w.............",
        "..w...gggggg....",
        "..g..ggggggggg..",
        "....wgggggggdd..",
        "...wwwggggjgdd..",
        ".wwwwwwwggwmmm..",
        ".wwwwwwwwwwmnn..",
        "..wwwwwwwwwmm...",
        "..wwwwwwwww.....",
        "..wwwwwwww......",
        "..wwwwwww.......",
        "................",
        "................",
    ],
}


def draw(px, rows):
    for y, row in enumerate(rows):
        for x, ch in enumerate(row):
            if ch != ".":
                px[x, y] = PALETTE[ch]


# Diagonal pairs, same as Ollie: front-left with back-right. An in-phase
# trot reads as hopping at this size.
LEGS = {
    "down": ((4, 5), (8, 9)),
    "up":   ((4, 5), (8, 9)),
    "right": ((2, 3), (7, 8)),
}


def legs(px, facing, step):
    front, back = LEGS[facing]
    lift_f = 1 if step > 0 else 0
    lift_b = 1 if step < 0 else 0

    for x in front:
        px[x, 14 - lift_f] = PALETTE["c"]
        if not lift_f:
            px[x, 15] = PALETTE["w"]
    for x in back:
        px[x, 14 - lift_b] = PALETTE["c"]
        if not lift_b:
            px[x, 15] = PALETTE["w"]


def make(facing, step, mirror):
    img = Image.new("RGBA", (CELL, CELL), (0, 0, 0, 0))
    px = img.load()
    draw(px, BODY[facing])
    legs(px, facing, step)
    return img.transpose(Image.FLIP_LEFT_RIGHT) if mirror else img


WALK = (0, 1, 0, -1)

sheet = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
for row, facing, mirror in ((0, "down", False), (1, "right", True),
                            (2, "right", False), (3, "up", False)):
    for col, step in enumerate(WALK):
        sheet.paste(make(facing, step, mirror),
                    (col * (CELL + GAP), row * (CELL + GAP)))

out = "Assets/_Project/Art/Characters/rufus_walk.png"
sheet.save(out)
print(f"wrote {out}  {sheet.size[0]}x{sheet.size[1]}")
