#!/usr/bin/env python3
"""
Generates Gola Goalsworth's walk sheet.

Gola personifies the first ingredient of a good puzzle: a clear goal. He is
drawn to read as "the objective" at a glance - short, round, officious, and
never without the little gold finish-flag he plants wherever he wants you to
get to. Gold is reserved for him; nothing else in the study uses it.

Output matches the detective sheet exactly so one slicer handles both:
16x16 cells, 1px gaps, no outer margin -> 67x67, rows are
0 down, 1 left, 2 right, 3 up, four frames each.

    python3 Tools/gen_gola.py
"""
from PIL import Image

CELL, GAP, COLS, ROWS = 16, 1, 4, 4
SIZE = CELL * COLS + GAP * (COLS - 1)

OUTLINE = (43, 29, 22, 255)
SKIN    = (232, 184, 138, 255)
SKIN_SH = (198, 145, 106, 255)
RED     = (192, 57, 43, 255)
RED_HI  = (224, 90, 74, 255)
NAVY    = (63, 75, 107, 255)
TASH    = (107, 74, 47, 255)
GOLD    = (242, 193, 78, 255)
POLE    = (138, 106, 74, 255)


def frame():
    return Image.new("RGBA", (CELL, CELL), (0, 0, 0, 0))


def hline(px, x0, x1, y, c):
    for x in range(x0, x1 + 1):
        if 0 <= x < CELL and 0 <= y < CELL:
            px[x, y] = c


def dot(px, x, y, c):
    if 0 <= x < CELL and 0 <= y < CELL:
        px[x, y] = c


def flag(px, top):
    """
    The finish-flag, always drawn in his right hand at x=12. Left-facing frames
    are produced by mirroring the whole frame, so the flag stays in the same
    hand instead of teleporting between them.
    """
    x = 12
    for y in range(top, top + 10):
        dot(px, x, y, POLE)
    # a three-row pennant tapering away from the pole
    for i, width in enumerate((3, 2, 1)):
        for w in range(1, width + 1):
            dot(px, x + w, top + i, GOLD)


def body(px, dy, facing, step):
    """
    dy    - vertical bob applied to everything above the feet
    facing- 'down' | 'up' | 'right'   ('left' is 'right' mirrored by make)
    step  - -1, 0 or +1; which way the legs are swinging

    Gola sits a pixel lower and has stubbier legs than the detective on
    purpose: next to him he should read as short and round before you have
    registered anything else about him.
    """
    # --- cap ---
    hline(px, 6, 10, 3 + dy, RED_HI)
    hline(px, 5, 11, 4 + dy, RED)

    # --- head ---
    for y in (5, 6, 7):
        hline(px, 6, 10, y + dy, SKIN)

    if facing == "down":
        dot(px, 5, 6 + dy, SKIN_SH)
        dot(px, 11, 6 + dy, SKIN_SH)
        dot(px, 7, 6 + dy, OUTLINE)
        dot(px, 9, 6 + dy, OUTLINE)
        hline(px, 6, 10, 7 + dy, TASH)
    elif facing == "right":
        # profile: nose out front, one eye, moustache only on the facing side
        dot(px, 11, 6 + dy, SKIN)
        dot(px, 9, 6 + dy, OUTLINE)
        hline(px, 9, 11, 7 + dy, TASH)
        dot(px, 5, 6 + dy, SKIN_SH)
    # 'up' keeps the back of his head blank

    # --- waistcoat ---
    hline(px, 6, 10, 8 + dy, RED)
    for y in (9, 10):
        hline(px, 5, 11, y + dy, RED)
    if facing == "down":
        dot(px, 8, 9 + dy, GOLD)
    hline(px, 5, 11, 11 + dy, NAVY)

    # --- legs: feet stay planted so the bob reads as weight, not float ---
    left_x, right_x = 6 + max(0, -step), 9 + max(0, step)
    hline(px, left_x, left_x + 1, 12, NAVY)
    hline(px, right_x, right_x + 1, 12, NAVY)
    hline(px, left_x, left_x + 1, 13, OUTLINE)
    hline(px, right_x, right_x + 1, 13, OUTLINE)


def make(facing, step, dy, mirror):
    img = frame()
    px = img.load()
    flag(px, 3 + dy)
    body(px, dy, facing, step)
    return img.transpose(Image.FLIP_LEFT_RIGHT) if mirror else img


# frame 0 is the standing pose; 1-3 are the walk, bobbing on the off-beats
WALK = ((0, 0), (-1, -1), (0, 0), (1, -1))

sheet = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
for row, facing, mirror in ((0, "down", False), (1, "right", True),
                           (2, "right", False), (3, "up", False)):
    for col, (step, dy) in enumerate(WALK):
        sheet.paste(make(facing, step, dy, mirror), (col * (CELL + GAP), row * (CELL + GAP)))

out = "../Assets/_Project/Art/Characters/gola_walk.png"
sheet.save(out)
print(f"wrote {out}  {sheet.size[0]}x{sheet.size[1]}")
