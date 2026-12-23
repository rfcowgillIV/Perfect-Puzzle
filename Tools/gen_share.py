#!/usr/bin/env python3
"""
Two pictures of the house for the web page, cut from docs/img/title.jpg, which is
a still from the game: the one a phone shows when the link is sent to somebody,
and the small one that is put together piece by piece while the game loads.

    python3 Tools/gen_share.py
"""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
ROOT = Path(__file__).resolve().parent.parent; OUT = ROOT/"Assets/WebGLTemplates/Responsive"
house = Image.open(ROOT/"docs/img/title.jpg").convert("RGB")
house.resize((640, 360), Image.LANCZOS).save(OUT/"loading.jpg", quality=78, progressive=False)

card = house.crop((0, 0, 1600, 840)).resize((1200, 630), Image.LANCZOS); d = ImageDraw.Draw(card)
font = ImageFont.truetype(str(ROOT/"Assets/_Project/Art/Fonts/Jersey20-Regular.ttf"), 92)
for i, line in enumerate(("The Perfect", "Puzzle")):
    for dx, dy in ((4, 4), (0, 4), (4, 0)): d.text((44+dx, 26+i*74+dy), line, font=font, fill=(18, 16, 40))
    d.text((44, 26+i*74), line, font=font, fill=(255, 226, 138))
card.save(OUT/"share.jpg", quality=84); print("two pictures", [(OUT/n).stat().st_size for n in ("loading.jpg", "share.jpg")])
