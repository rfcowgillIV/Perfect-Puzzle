#!/usr/bin/env python3
"""
The little pictures of the rooms on the plan of the house, cut from the stills
that the "look" workflow takes of the real thing.

    python3 Tools/gen_house_plan.py <folder of stills>
"""
import sys
from pathlib import Path
from PIL import Image, ImageEnhance
OUT = Path(__file__).resolve().parent.parent/"Assets/_Project/Art/Jigsaw"; src = Path(sys.argv[1]); W, H = 248, 118
for room in ("home", "hall", "greenhouse", "study", "backstage", "lecture", "workshop", "library", "garden", "gallery"):
    if not (src/f"house_{room}_wide.png").exists(): print("no still of", room); continue
    im = Image.open(src/f"house_{room}_wide.png").convert("RGB"); w, h = im.size; cw = w*0.80; ch = cw*H/W; x = (w-cw)/2; y = h*0.03
    im = im.crop((int(x), int(y), int(x+cw), int(y+ch))).resize((W, H), Image.LANCZOS)
    ImageEnhance.Contrast(ImageEnhance.Brightness(im).enhance(1.12)).enhance(1.05).save(OUT/f"room_{room}.png")
print("ten little rooms")
