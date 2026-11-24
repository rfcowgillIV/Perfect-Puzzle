#!/usr/bin/env python3
"""
Generates Captain Constraint's walk sheet.

The Captain personifies the second ingredient: rules worth obeying. He is drawn
as Gola's opposite in every readable dimension - tall where Gola is squat, navy
and brass where Gola is red and gold, rigid where Gola bustles - so that at
16 pixels the player can tell which of them is in the room without reading a
name. He carries a measuring rule, held like a sword.

Same layout as the other character sheets: 16x16 cells, 1px gaps, no outer
margin -> 67x67, rows 0 down, 1 left, 2 right, 3 up, four frames each.

    python3 Tools/gen_captain.py
"""
from PIL import Image

CELL, GAP, COLS, ROWS = 16, 1, 4, 4
SIZE = CELL * COLS + GAP * (COLS - 1)

OUTLINE = (28, 30, 44, 255)
SKIN    = (226, 176, 136, 255)
SKIN_SH = (190, 140, 102, 255)
NAVY    = (42, 54, 96, 255)
NAVY_HI = (64, 80, 134, 255)
BRASS   = (198, 160, 72, 255)
TROUSER = (30, 36, 60, 255)
TASH    = (222, 220, 214, 255)   # a magnificent white moustache
RULE    = (214, 190, 140, 255)


def frame():
    return Image.new("RGBA", (CELL, CELL), (0, 0, 0, 0))


def hline(px, x0, x1, y, c):
    for x in range(x0, x1 + 1):
        if 0 <= x < CELL and 0 <= y < CELL:
            px[x, y] = c


def dot(px, x, y, c):
    if 0 <= x < CELL and 0 <= y < CELL:
        px[x, y] = c


def measuring_rule(px, top):
    """
    Held upright in his right hand. The graduations sit ON the rule rather than
    poking out of it - drawn as spurs they read as the rungs of a ladder.
    """
    x = 12
    for y in range(top, top + 12):
        dot(px, x, y, RULE)
    for y in range(top + 2, top + 12, 3):
        dot(px, x, y, BRASS)


def body(px, dy, facing, step):
    """
    dy    - vertical bob
    facing- 'down' | 'up' | 'right'  ('left' is 'right' mirrored by make)
    step  - -1, 0 or +1, which way the legs are swinging

    He stands a pixel taller than the detective and two taller than Gola, and
    his legs are a pixel longer, so the height difference survives the squint
    test even when the colours do not.
    """
    # --- shako: tall, with a brass band ---
    # Everything above the knees starts at y=1, not y=0: on the bob frames dy is
    # -1, and at y=0 the top of the hat was being cut off by the cell edge.
    hline(px, 6, 9, 1 + dy, NAVY)
    hline(px, 6, 9, 2 + dy, NAVY_HI)
    hline(px, 6, 9, 3 + dy, BRASS)

    # --- head ---
    for y in (4, 5, 6):
        hline(px, 6, 9, y + dy, SKIN)
    dot(px, 10, 5 + dy, SKIN_SH)

    if facing == "down":
        dot(px, 7, 5 + dy, OUTLINE)
        dot(px, 9, 5 + dy, OUTLINE)
        hline(px, 6, 9, 6 + dy, TASH)
    elif facing == "right":
        dot(px, 10, 5 + dy, SKIN)      # nose
        dot(px, 9, 5 + dy, OUTLINE)
        hline(px, 8, 10, 6 + dy, TASH)
    # 'up' shows the back of the shako only

    # --- coat, with epaulettes and a double row of buttons ---
    hline(px, 5, 10, 7 + dy, BRASS)    # epaulettes
    for y in (8, 9, 10):
        hline(px, 6, 9, y + dy, NAVY)
    if facing == "down":
        dot(px, 7, 8 + dy, BRASS)
        dot(px, 8, 8 + dy, BRASS)
        dot(px, 7, 10 + dy, BRASS)
        dot(px, 8, 10 + dy, BRASS)
    hline(px, 6, 9, 11 + dy, BRASS)    # belt

    # --- legs: planted, so the bob reads as weight ---
    left_x, right_x = 6 + max(0, -step), 8 + max(0, step)
    for y in (12, 13):
        hline(px, left_x, left_x + 1, y, TROUSER)
        hline(px, right_x, right_x + 1, y, TROUSER)
    hline(px, left_x, left_x + 1, 14, OUTLINE)
    hline(px, right_x, right_x + 1, 14, OUTLINE)


def make(facing, step, dy, mirror):
    img = frame()
    px = img.load()
    measuring_rule(px, 1 + dy)
    body(px, dy, facing, step)
    return img.transpose(Image.FLIP_LEFT_RIGHT) if mirror else img


# frame 0 stands to attention; 1-3 march, with a crisper bob than Gola's amble
WALK = ((0, 0), (-1, -1), (0, 0), (1, -1))

sheet = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
for row, facing, mirror in ((0, "down", False), (1, "right", True),
                            (2, "right", False), (3, "up", False)):
    for col, (step, dy) in enumerate(WALK):
        sheet.paste(make(facing, step, dy, mirror), (col * (CELL + GAP), row * (CELL + GAP)))

out = "../Assets/_Project/Art/Characters/captain_walk.png"
sheet.save(out)
print(f"wrote {out}  {sheet.size[0]}x{sheet.size[1]}")
