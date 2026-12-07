#!/usr/bin/env python3
"""
Generates Dial's walk sheet.

Dial personifies the fifth ingredient: the difficulty curve. The thing a
difficulty curve does is READ you and adjust, so Dial is a walking gauge -
a round brass-rimmed dial with a needle that moves.

Silhouette first, as always. The cast is now crowded and every one of them
has to be identifiable at sixteen pixels from shape alone:

    detective   upright rectangle
    Gola        short rectangle, gold flag
    Captain     tall rectangle, measuring rule
    Clue twins  matched rectangles, different coats
    Madame      triangle, flared gown
    Dial        CIRCLE

Nobody else is round. That is the whole design, and it is worth more than
any amount of detail inside the shape.

Teal and brass, which no other character uses - Gola is red, the Captain
navy, Clue green, Clue-ette plum, Madame black and gold, the detective
purple and brown.

The needle is the prop, and it is the right one for the same reason the fan
was right for Madame: it does the character's job. It swings to a different
angle in every frame, so Dial reads as constantly taking a measurement of
you - which is exactly what a difficulty curve is.

Same layout as the other sheets: 16x16 cells, 1px gaps -> 67x67, rows are
0 down, 1 left, 2 right, 3 up, four frames each.

    python3 Tools/gen_dial.py
"""
from PIL import Image

CELL, GAP, COLS = 16, 1, 4
SIZE = CELL * COLS + GAP * (COLS - 1)

OUTLINE  = (22, 30, 32, 255)
TEAL     = (44, 116, 120, 255)
TEAL_HI  = (70, 158, 158, 255)
TEAL_SH  = (28, 82, 88, 255)
BRASS    = (196, 148, 70, 255)
BRASS_HI = (234, 196, 116, 255)
FACE     = (226, 232, 226, 255)   # the dial face, pale so the needle reads
SKIN     = (238, 198, 160, 255)
SKIN_SH  = (204, 160, 122, 255)
HAIR     = (56, 48, 44, 255)
MOUTH    = (150, 100, 88, 255)


def hline(px, x0, x1, y, c):
    for x in range(x0, x1 + 1):
        if 0 <= x < CELL and 0 <= y < CELL:
            px[x, y] = c


def dot(px, x, y, c):
    if 0 <= x < CELL and 0 <= y < CELL:
        px[x, y] = c


# The body is a circle. Each entry is (y, x0, x1) and the widths are chosen
# so the edge reads as curved at this size - 6, 8, 10, 10, 10, 8, 6.
#
# It sits one row lower than it used to, and so does the head, because the
# head used to start on row 0 with nothing above it. The walk bobs the body
# up a pixel on two frames in four, and on those frames the top row of hair
# was simply clipped off the top of the cell - so his head changed shape
# twice a cycle. At sixteen pixels that does not read as a bob, it reads as
# a head that is not quite there.
CIRCLE = ((6, 5, 10), (7, 4, 11), (8, 3, 12),
          (9, 3, 12), (10, 3, 12), (11, 4, 11), (12, 5, 10))

# Where the needle points, per frame. It never repeats inside a cycle, so the
# gauge looks like it is reacting rather than ticking.
# Always upward, never across: a sweep, not a pendulum.
NEEDLE = ((-2, -4), (0, -4), (2, -4), (1, -4))


def head(px, dy, facing):
    """
    Five rows of head, three of them face.

    It was four rows with two of face, and the face was four pixels wide
    with both eyes crammed into the same row as the hair that framed them.
    There is no arrangement of two rows that reads as a face: you get a
    forehead and a pair of dots, and the eye gives up and goes to the big
    pale dial instead. Three rows buys a brow, an eye line and a mouth,
    which is the minimum a face needs to be a face.

    Widening it from four pixels to six matters as much. Eyes two pixels
    apart are a single smudge; three apart are two eyes.
    """
    hline(px, 5, 10, 1 + dy, HAIR)        # crown

    # Row 2 is hair at the temples and skin in the middle: a hairline that
    # has gone back a bit, which buys a row of forehead above the eyes
    # without costing a row anywhere else. Eyes sitting directly under a
    # solid band of hair read as part of the fringe rather than as eyes,
    # and there was no row to spare to separate them.
    hline(px, 6, 9, 2 + dy, SKIN)
    for x in (4, 5, 10, 11):
        dot(px, x, 2 + dy, HAIR)

    for y in (3, 4, 5):                   # the face block
        hline(px, 5, 10, y + dy, SKIN)
    for y in (3, 4):                      # hair down both sides
        dot(px, 4, y + dy, HAIR)
        dot(px, 11, y + dy, HAIR)

    # Eyes on the top face row, mouth on the bottom one, and the row
    # between them left as plain skin.
    #
    # The first attempt put the eyes and the mouth on adjacent rows and
    # shaded the bridge between the eyes. Every dark pixel in the face was
    # then touching another one, and four pixels of varying darkness in a
    # row do not read as two eyes - they read as one bar, and the whole
    # face reads as a mask. Dark marks need light between them or they
    # merge. That is the entire trick at this size.
    if facing == "down":
        dot(px, 6, 3 + dy, OUTLINE)       # eyes, three apart, nothing between
        dot(px, 9, 3 + dy, OUTLINE)
        hline(px, 7, 8, 5 + dy, MOUTH)
    elif facing == "right":
        dot(px, 4, 3 + dy, HAIR)          # back of the head
        dot(px, 4, 4 + dy, HAIR)
        dot(px, 9, 3 + dy, OUTLINE)       # the one eye you can see
        dot(px, 11, 4 + dy, SKIN)         # nose, past the cheek
        dot(px, 8, 5 + dy, MOUTH)
    else:
        # Facing away: the back of his head, all hair and no face.
        hline(px, 6, 9, 2 + dy, HAIR)
        for y in (3, 4, 5):
            hline(px, 5, 10, y + dy, HAIR)
        dot(px, 4, 3 + dy, HAIR)
        dot(px, 11, 3 + dy, HAIR)


def dial(px, dy, facing, frame):
    """The round body: brass rim, pale face, a needle that swings."""
    for y, x0, x1 in CIRCLE:
        hline(px, x0, x1, y + dy, BRASS)

    # Face inset one pixel inside the rim, so the brass reads as a rim.
    if facing == "up":
        # Seen from behind it is a plain brass back, no face and no needle -
        # the measurement is something Dial shows you, not something he wears.
        for y, x0, x1 in CIRCLE[1:-1]:
            hline(px, x0 + 1, x1 - 1, y + dy, TEAL)
        hline(px, 5, 10, 9 + dy, TEAL_SH)
        return

    for y, x0, x1 in CIRCLE[1:-1]:
        hline(px, x0 + 1, x1 - 1, y + dy, FACE)

    # Tick marks hug the top rim in an arc. An earlier version put two of
    # them level with each other halfway down and the result was a FACE -
    # two eyes with the needle as a mouth, which is all anyone could see
    # once they had seen it. Pareidolia wins every argument at this size, so
    # the fix is to leave no pair of marks sitting where eyes would be.

    dot(px, 4, 9 + dy, TEAL_SH)
    dot(px, 6, 7 + dy, TEAL_SH)
    dot(px, 9, 7 + dy, TEAL_SH)
    dot(px, 11, 9 + dy, TEAL_SH)

    # The needle pivots at the BOTTOM of the face and sweeps the top half,
    # the way a real gauge does. Pivoting it from the centre let it swing
    # below the midline, and anything horizontal across the middle of a pale
    # circle reads as a mouth. Dark, not brass: brass on cream is nearly the
    # same value and the needle vanished at size. The needle is the whole
    # character, so it gets the strongest contrast in the sprite.
    cx, cy = 7, 11 + dy
    dx, dy_n = NEEDLE[frame]
    step_x = (1 if dx > 0 else -1 if dx < 0 else 0)
    step_y = (1 if dy_n > 0 else -1 if dy_n < 0 else 0)
    for i in range(1, max(abs(dx), abs(dy_n)) + 1):
        dot(px, cx + step_x * min(i, abs(dx)),
            cy + step_y * min(i, abs(dy_n)), OUTLINE)
    dot(px, cx, cy, OUTLINE)              # the hub
    dot(px, cx, cy - 1, OUTLINE)


def legs(px, step):
    """Short and stumpy, because a circle on long legs reads as a lollipop."""
    hline(px, 5, 6, 13, TEAL_SH)
    hline(px, 9, 10, 13, TEAL_SH)
    hline(px, 5, 6, 14 + max(0, step), OUTLINE)
    hline(px, 9, 10, 14 - min(0, step), OUTLINE)


def make(facing, step, dy, frame, mirror):
    img = Image.new("RGBA", (CELL, CELL), (0, 0, 0, 0))
    px = img.load()
    head(px, dy, facing)
    dial(px, dy, facing, frame)
    legs(px, step)
    return img.transpose(Image.FLIP_LEFT_RIGHT) if mirror else img


WALK = ((0, 0), (1, -1), (0, 0), (-1, -1))

sheet = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
for row, facing, mirror in ((0, "down", False), (1, "right", True),
                            (2, "right", False), (3, "up", False)):
    for col, (step, dy) in enumerate(WALK):
        sheet.paste(make(facing, step, dy, col, mirror),
                    (col * (CELL + GAP), row * (CELL + GAP)))

out = "Assets/_Project/Art/Characters/dial_walk.png"
sheet.save(out)
print(f"wrote {out}  {sheet.size[0]}x{sheet.size[1]}")
