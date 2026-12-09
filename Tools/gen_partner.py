#!/usr/bin/env python3
"""
Generates the Partner's walk sheet.

The Partner is who the detective has been making the puzzle for the whole
game, and who plays it at the end. Drawn from a photograph Freddie sent, of
Brandon, who the real present is for.

What makes him recognisable at sixteen pixels is a palette nobody else in
the cast has: a DUSTY ROSE cable sweater and rose sneakers, against a dark
ball cap and light jeans. The game's other characters are red and gold,
navy, green, plum, black and gold, teal and brass, olive and chalk. Pink
is his alone, and at this size colour carries further than any feature.

Silhouette: a ball cap, which is the only brimmed-and-not-tall headwear in
the game. The detective wears a fedora (a band and a wide flat brim); this
is a low crown with a brim out the front, and in profile they read apart.

The cap is deliberately plain. The photo's cap carries a team's wordmark,
and reproducing somebody's trademark into a sprite sheet is not something
to do casually for a logo that would be four unreadable pixels anyway.
Plain dark cap, same shape, same silhouette.

Layout matches the rest of the cast: 16x16 cells, 1px gaps -> 67x67, rows
0 down, 1 left, 2 right, 3 up, four frames each. Row 0 stays empty so the
walk's bob has headroom.

    python3 Tools/gen_partner.py
"""
from PIL import Image

CELL, GAP, COLS = 16, 1, 4
SIZE = CELL * COLS + GAP * (COLS - 1)

PALETTE = {
    ".": (0, 0, 0, 0),
    "k": (34, 34, 40, 255),     # cap
    "K": (54, 54, 62, 255),     # cap, lit edge
    "s": (240, 208, 174, 255),  # skin
    "h": (206, 170, 136, 255),  # skin shadow
    "j": (30, 26, 34, 255),     # eyes
    # Cooled and greyed off the skin's hue, not just darkened.
    #
    # The first pass separated beard from skin by VALUE alone - both warm
    # tans, one darker. At 16 pixels that reads as a heavy jaw, because a
    # face is already darker under the cheekbones and the eye reads the
    # band as shading. Pulling the hue towards grey is what makes it a
    # beard: it stops being the same material as the face. It is also
    # closer to the photograph, where the grey is the first thing you see.
    "b": (104, 96, 92, 255),    # beard
    "B": (146, 142, 138, 255),  # beard, the grey coming through
    "w": (216, 152, 156, 255),  # dusty rose sweater
    "v": (186, 122, 128, 255),  # sweater, cable shadow
    "d": (124, 154, 192, 255),  # light jeans
    "e": (98, 126, 162, 255),   # jeans shadow
    "r": (170, 88, 94, 255),    # rose sneaker
    "o": (238, 234, 228, 255),  # white sole
}

# Rows 0-12; the legs are rows 13-15 and vary with the step.
#
# NO BODY BOB, unlike Dial and Aha. A bob lifts the torso a pixel on two
# frames in four, which works for a circle on legs but tore this one apart:
# the sweater rose, the feet stayed planted, and a gap opened between them
# so he walked in two pieces. A humanoid with thin legs animates by moving
# the LEGS, not by hopping the body - which is also how the detective has
# always worked.
#
# The beard is sideburns, then a full row, then a lighter tip. The first
# pass drew it as one wide band across the jaw and it read as a scarf.
# A beard needs to attach to the sides of the face or it is just a dark
# stripe under the nose.
BODY = {
    "down": [
        "................",
        ".....kkkkkk.....",
        "....kkkkkkkk....",
        "...KkkkkkkkkK...",   # the brim, out past the face
        ".....ssssss.....",
        ".....sjssjs.....",   # eyes, three apart
        "....bssssssb....",   # sideburns
        ".....bbbbbb.....",
        "......BBBB......",   # the grey coming through
        "....wwwwwwww....",
        "....vwwwwwwv....",   # knit, shadowed at the sides
        "....wwwwwwww....",
        ".....wwwwww.....",
    ],
    "right": [
        "................",
        ".....kkkkkk.....",
        "....kkkkkkkk....",
        "....kkkkkkkkKK..",   # brim points the way he is going
        ".....ssssss.....",
        ".....ssjsss.....",
        "....bssssssh....",
        ".....bbbbbb.....",
        "......BBBB......",
        "....wwwwwwww....",
        "....vwwwwwwv....",
        "....wwwwwwww....",
        ".....wwwwww.....",
    ],
    "up": [
        "................",
        ".....kkkkkk.....",
        "....kkkkkkkk....",
        "....kkkkkkkk....",   # no brim from behind
        ".....kkkkkk.....",
        "....bbbbbbbb....",   # hair below the cap - no beard from behind
        ".....bbbbbb.....",
        "......wwww......",   # collar
        "....wwwwwwww....",
        "....vwwwwwwv....",
        "....vwwwwwwv....",
        "....wwwwwwww....",
        ".....wwwwww.....",
    ],
}


def draw(px, rows, dy):
    for y, row in enumerate(rows):
        for x, ch in enumerate(row):
            c = PALETTE[ch]
            if c[3] == 0:
                continue
            ty = y + dy
            if 0 <= ty < CELL:
                px[x, ty] = c


def legs(px, step):
    """Jeans, then a rose sneaker with a white sole under each.

    Two rows for the shoe so the sole shows. One row would make them a
    pair of dark blocks and lose the thing that reads from across a room,
    which is that his shoes match his jumper.

    A lifted foot moves up a row and loses its sole off the bottom, which
    is what a foot mid-step looks like.
    """
    lift_l = 1 if step > 0 else 0
    lift_r = 1 if step < 0 else 0
    for x in (5, 6):
        px[x, 13 - lift_l] = PALETTE["d"]
        px[x, 14 - lift_l] = PALETTE["r"]
        if not lift_l:
            px[x, 15] = PALETTE["o"]
    for x in (8, 9):
        px[x, 13 - lift_r] = PALETTE["e"]
        px[x, 14 - lift_r] = PALETTE["r"]
        if not lift_r:
            px[x, 15] = PALETTE["o"]


def make(facing, step, dy, mirror):
    img = Image.new("RGBA", (CELL, CELL), (0, 0, 0, 0))
    px = img.load()
    draw(px, BODY[facing], dy)
    legs(px, step)
    return img.transpose(Image.FLIP_LEFT_RIGHT) if mirror else img


WALK = ((0, 0), (1, 0), (0, 0), (-1, 0))

sheet = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
for row, facing, mirror in ((0, "down", False), (1, "right", True),
                            (2, "right", False), (3, "up", False)):
    for col, (step, dy) in enumerate(WALK):
        sheet.paste(make(facing, step, dy, mirror),
                    (col * (CELL + GAP), row * (CELL + GAP)))

out = "Assets/_Project/Art/Characters/partner_walk.png"
sheet.save(out)
print(f"wrote {out}  {sheet.size[0]}x{sheet.size[1]}")
