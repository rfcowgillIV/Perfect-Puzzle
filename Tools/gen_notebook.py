"""The notebook page, as a 9-sliced UI sprite.

Freddie's note was that the notebook "just looks like a floating piece of
paper". It was: a flat cream rectangle with no edge, no spine and no thickness.

Constraint that shapes the whole drawing: a 9-sliced sprite stretches its
middle in both directions, its left and right columns vertically, and its top
and bottom rows horizontally. So anything with vertical detail has to live in
the left column and be uniform down its length, and anything rhythmic - ruled
lines, stitching - cannot be in the sprite at all, because stretching smears
it. Those are drawn as separate elements by the scene builder.

    python3 Tools/gen_notebook.py
"""
from PIL import Image, ImageDraw

OUT = 'Assets/_Project/Art/UI/notebook_page.png'

SIZE = 96          # square, so the 9-slice border is the same on every side
BORDER = 28        # must be set as the sprite's border in the importer

PAPER = (237, 227, 204, 250)
PAPER_EDGE = (224, 211, 183, 250)
OUTLINE = (176, 158, 124, 255)
SPINE = (206, 188, 150, 255)
SPINE_DARK = (168, 148, 112, 255)
SPINE_LIGHT = (243, 235, 216, 255)
TOP_SHADE = (214, 201, 173, 250)

img = Image.new('RGBA', (SIZE, SIZE), (0, 0, 0, 0))
d = ImageDraw.Draw(img)

# The page, with corners rounded enough to read as paper rather than a div.
d.rounded_rectangle([0, 0, SIZE - 1, SIZE - 1], radius=9, fill=PAPER,
                    outline=OUTLINE, width=1)

# A second, lighter outline just inside, which is what gives a flat fill the
# suggestion of thickness.
d.rounded_rectangle([1, 1, SIZE - 2, SIZE - 2], radius=8, outline=PAPER_EDGE,
                    width=1)

# Top shading. Lives in the top row of the slice, so it stretches sideways and
# stays uniform downwards - which is exactly what a strip of shade wants.
#
# Drawn on its own layer and composited. ImageDraw REPLACES pixels rather than
# blending them, so drawing these directly with an alpha of 70 punched the top
# five rows of the page down to nearly transparent - which in the game read as
# a dark bar across the top of the notebook, with the title sitting in the
# hole.
shade = Image.new('RGBA', (SIZE, SIZE), (0, 0, 0, 0))
sd = ImageDraw.Draw(shade)
for i in range(5):
    a = int(70 * (1 - i / 5))
    sd.line([(2 + i, 2 + i), (SIZE - 3 - i, 2 + i)], fill=TOP_SHADE[:3] + (a,))
img.alpha_composite(shade)
d = ImageDraw.Draw(img)

# The spine, in the left column: a darker band, a hard rule where the paper
# folds, and a highlight on the paper side of it. Uniform top to bottom.
d.rectangle([1, 1, 13, SIZE - 2], fill=SPINE)
d.line([(14, 1), (14, SIZE - 2)], fill=SPINE_DARK)
d.line([(16, 1), (16, SIZE - 2)], fill=SPINE_LIGHT)
d.line([(4, 1), (4, SIZE - 2)], fill=SPINE_DARK)

# Round the spine back off at the corners so it does not sit square inside a
# rounded page.
corner = Image.new('RGBA', (SIZE, SIZE), (0, 0, 0, 0))
ImageDraw.Draw(corner).rounded_rectangle([0, 0, SIZE - 1, SIZE - 1], radius=9,
                                         fill=(255, 255, 255, 255))
img.putalpha(Image.composite(img.getchannel('A'),
                             Image.new('L', (SIZE, SIZE), 0),
                             corner.getchannel('A')))

img.save(OUT)
print(f'wrote {OUT}  {SIZE}x{SIZE}, 9-slice border {BORDER}')
