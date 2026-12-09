#!/usr/bin/env python3
"""
Generates Ollie's walk sheet. Drawn from a photograph Freddie sent.

Ollie is a chihuahua, and at sixteen pixels a chihuahua is EARS. Everything
else about him - white body, dark saddle patch, pale chest - is shared with
half the small dogs in the world, but two upright triangles taller than his
own skull are a silhouette nobody else in this game has. So they get drawn
first and everything else is fitted around them: four pixels of ear above a
five pixel head, which is wrong anatomically and correct at this size.

Inside the ear is warm (the photo's are lit through from behind and glow
amber); the outer edge is dark. Two colours per ear is the whole trick -
one flat shape reads as a horn.

The face: a white blaze up the centre, dark patches around both eyes, and a
dark muzzle. The patches matter more than the eyes - at this size an eye is
one pixel and reads as noise, but a dark mask around it reads as a face
looking at you.

He is SMALL. Ten pixels tall against the detective's fifteen, sitting low
in the cell with headroom above the ears rather than above the head. A dog
drawn to the same height as a person reads as a wolf.

No body bob, same as the Partner: at this size a bob tears a short-legged
animal off its own feet. The legs do the walking.

Layout matches the rest of the cast: 16x16 cells, 1px gaps -> 67x67, rows
0 down, 1 left, 2 right, 3 up, four frames each.

    python3 Tools/gen_ollie.py
"""
from PIL import Image

CELL, GAP, COLS = 16, 1, 4
SIZE = CELL * COLS + GAP * (COLS - 1)

PALETTE = {
    ".": (0, 0, 0, 0),
    "w": (247, 244, 238, 255),  # white coat, lit
    "c": (214, 206, 196, 255),  # coat shadow
    "k": (58, 48, 46, 255),     # dark patches, ear rims, saddle
    "K": (86, 72, 66, 255),     # the same, lifted
    "e": (206, 142, 96, 255),   # inside the ear, warm
    "E": (232, 180, 134, 255),  # inside the ear, lit
    "m": (104, 90, 88, 255),    # muzzle
    "n": (38, 32, 32, 255),     # nose
    "j": (26, 22, 24, 255),     # eye
    "t": (228, 214, 200, 255),  # tail, paler
}

# Rows 0-11 are the dog; 12-15 are legs and shadow, set per step.
#
# Ear construction, reading down: a one-pixel tip in rim colour, then two
# rows of warm inner with a rim either side, then the base meeting the
# skull. Any less and it is a spike; any more and he is a rabbit.
BODY = {
    "down": [
        "................",
        "................",
        "...k......k.....",
        "...kE....Ek.....",
        "..kEe....eEk....",
        "..kEe....eEk....",
        "...kwwwwwwk.....",
        "...wwjwwjww.....",
        "...wwkwwkww.....",
        "....wmmmmw......",
        "....wmnnmw......",
        ".....wmmw.......",
        "....wwwwww......",
        "....wwwwww......",
        "................",
        "................",
    ],
    # Facing away: no face, so the ears and the black hip patch carry him.
    "up": [
        "................",
        "................",
        "...k......k.....",
        "...kk....kk.....",
        "..kkk....kkk....",
        "..kkk....kkk....",
        "...kwwwwwwk.....",
        "...wwwwwwww.....",
        "...wwwwwwww.....",
        "....wwwwww..c...",
        "....wkkwww..c...",
        "....wkkwww...c..",
        "....wwwwww......",
        "....wwwwww......",
        "................",
        "................",
    ],
    # Profile. The far ear is dropped entirely - two whole ears side by side
    # at this size make a two-headed dog - and the near one sits on the back
    # of the skull where it belongs, not floating above the spine.
    "right": [
        "................",
        "................",
        "................",
        "................",
        "..........kk....",
        "..........kE....",
        ".........wkE....",
        ".........wwww...",
        "...wwwwwwwwjww..",
        ".kwwwwwwwwwwmmn.",
        ".kwwwwwwwwwmm...",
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


# Four legs, and they alternate in diagonal pairs the way a real dog's do:
# front-left with back-right. At this size nobody reads the gait, but an
# in-phase trot looks like hopping and a diagonal one does not.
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

out = "Assets/_Project/Art/Characters/ollie_walk.png"
sheet.save(out)
print(f"wrote {out}  {sheet.size[0]}x{sheet.size[1]}")
