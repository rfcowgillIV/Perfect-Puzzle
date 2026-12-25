#!/usr/bin/env python3
"""
What hangs in the gallery: nine pictures, each of them twice.

Everything on the walls really happened. The stills in Reference/gallery are of
builds that were on the web on the date in their name, opened again and
photographed, so they can't be taken a second time once those builds are gone.
What is put together here is only ever put together out of the real thing: the
old sprites are the old sprites, the wave is the sound file, and the posts on
the rug are where the colliders were.

    python3 Tools/gen_gallery.py

Writes Art/Gallery/<name>_then.bytes and _now.bytes (JPEGs, which is why a
picture of a room doesn't cost what a room does), and thumbs.png for the walls.
"""
import math, subprocess
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw
ROOT = Path(__file__).resolve().parent.parent; REF = ROOT/"Reference/gallery"; OUT = ROOT/"Assets/_Project/Art/Gallery"; CAST = ROOT/"Assets/_Project/Art/Rooms/Cast"
W, H = 960, 600; NIGHT = (24, 22, 34)
ORDER = ["door", "study", "sheet", "cast", "lamps", "rug", "phone", "dogs", "voices"]
still = lambda n: Image.open(REF/f"{n}.jpg").convert("RGB")
def old(who): return Image.open(REF/f"old_{who}.png").convert("RGBA").crop((0, 0, 16, 16))
def new(who): return Image.open(CAST/f"cast_{who}_0_0.png").convert("RGBA")
def stand(on, s, cx, foot, k):
    """Whole pixels, and his feet on the line."""
    a = np.asarray(s)[..., 3] > 0; ys, xs = np.nonzero(a); s = s.crop((xs.min(), ys.min(), xs.max()+1, ys.max()+1)); s = s.resize((s.width*k, s.height*k), Image.NEAREST)
    on.paste(s, (round(cx-s.width/2), foot-s.height), s)

def sheet():
    """The first five, the way the picture machine drew them, and then the way they came out."""
    a = Image.open(ROOT/"Reference/sprite-skins/cast-sheet-1.png").convert("RGB"); g = a.getpixel((8, 8)); k = W/a.width
    b = a.resize((W, round(a.height*k)), Image.LANCZOS); then = Image.new("RGB", (W, H), g); then.paste(b, (0, (H-b.height)//2)); now = Image.new("RGB", (W, H), g)
    for x, who in zip((112, 292, 484, 668, 852), ("detective", "gola", "captain", "clue", "clue_ette")): stand(now, new(who), x, 462, 6)
    return then, now

def cast():
    """Everybody at once, each standing exactly where he used to."""
    rows = (("detective", "gola", "captain", "clue", "clue_ette"), ("misdirection", "dial", "aha", "ollie", "rufus")); pics = []
    for old_ones in (True, False):
        im = Image.new("RGB", (W, H), NIGHT); d = ImageDraw.Draw(im)
        for j, row in enumerate(rows):
            foot = 276+j*284; d.rectangle((40, foot, W-40, foot+3), fill=(52, 46, 64))
            for i, who in enumerate(row): stand(im, old(who) if old_ones else new(who), 112+i*184, foot, 14 if old_ones else 6)
        pics.append(im)
    return pics

def rug():
    """
    Nine posts, one to a square. Each box was .62 across and 1.1 high, on tiles
    a unit apart, and he is .60 across: see 68d4c4b, which took them away.
    """
    then = still("2026-12-17_study"); now = then.copy().convert("RGBA"); over = Image.new("RGBA", now.size, (0, 0, 0, 0)); d = ImageDraw.Draw(over)
    # Fitted to the four corners of the rug in the still, which is 3.5 to 6.5 by 1.5 to 4.5 and lies on the floor.
    fit = np.array(FLOOR); ys = np.array(UP)
    def P(x, y, z):
        q = fit@np.array([x, z, 1.0])+ys*y; return q[0]/q[2], q[1]/q[2]
    r = .31
    for z in (4, 3, 2):
        for x in (4, 5, 6):
            top = [P(x+a, 1.1, z+b) for a, b in ((-r, -r), (r, -r), (r, r), (-r, r))]; low = [P(x+a, 0, z+b) for a, b in ((-r, -r), (r, -r), (r, r), (-r, r))]
            for i, j, c in ((2, 3, 60), (3, 0, 80), (1, 2, 80), (0, 1, 118)): d.polygon([low[i], low[j], top[j], top[i]], fill=(255, 74, 58, c), outline=(255, 150, 130, 235))
            d.polygon(top, fill=(255, 120, 96, 150), outline=(255, 196, 176, 255))
    return then, Image.alpha_composite(now, over).convert("RGB")

def homography(src, dst):
    A = []
    for (x, z), (u, v) in zip(src, dst): A += [[x, z, 1, 0, 0, 0, -u*x, -u*z, -u], [0, 0, 0, x, z, 1, -v*x, -v*z, -v]]
    h = np.linalg.svd(np.array(A, float))[2][-1].reshape(3, 3); return h/h[2, 2]
def lens():
    """The rug's four corners give the floor. The camera's own angle gives which way is up."""
    s, c = math.sin(math.radians(34)), math.cos(math.radians(34)); th = math.tan(math.radians(17))/((W/H)/(16/9)); f = H/2/th
    # camera at (5, 7.5, cz): x right, up (0,c,s), into the room (0,-s,c)
    best = None
    for cz in np.arange(-8, -3, .01):
        for cy in (7.0, 7.5):
            p = lambda x, y, z: ((x-5)*f, (y-cy)*c+(z-cz)*s, -(y-cy)*s+(z-cz)*c)
            e = 0
            for (x, z), (u, v) in zip(SPOTS, SEEN): X, Y, D = p(x, .01, z); e += (W/2+X/D-u)**2+(H/2-Y*f/D-v)**2
            if best is None or e < best[0]: best = (e, cz, cy)
    e, cz, cy = best; print(f"rug: camera at height {cy}, {cz:.2f} back, {math.sqrt(e/4):.1f} px off at the corners")
    # [u*D, v*D, D] as a sum of x, z, 1 and y
    D = np.array([0, c, cy*s-cz*c]); Dy = -s; Y = np.array([0, s, -cy*c-cz*s]); Yy = c
    floor = np.array([np.array([f, 0, -5*f])+W/2*D, H/2*D-f*Y, D]); up = np.array([W/2*Dy, H/2*Dy-f*Yy, Dy]); return floor, up
SPOTS = [(3.5, 1.5), (6.5, 1.5), (6.5, 4.5), (3.5, 4.5)]; SEEN = [(353, 471), (607, 471), (584, 323), (377, 323)]       # measured off the still
FLOOR, UP = lens()

def phone():
    """His phone, as the picture came, with something round it so it is a phone."""
    pics = []
    for n in ("2026-12-18_phone", "2026-12-24_phone"):
        im = Image.new("RGB", (W, H), NIGHT); d = ImageDraw.Draw(im); s = still(n); k = 860/s.width; s = s.resize((860, round(s.height*k)), Image.LANCZOS); x, y = (W-s.width)//2, (H-s.height)//2
        d.rounded_rectangle((x-18, y-18, x+s.width+17, y+s.height+17), 52, fill=(10, 9, 13), outline=(96, 90, 108), width=3); m = Image.new("L", s.size, 0); ImageDraw.Draw(m).rounded_rectangle((0, 0, s.width-1, s.height-1), 36, fill=255); im.paste(s, (x, y), m); pics.append(im)
    return pics

def sound(path): return np.frombuffer(subprocess.run(["ffmpeg", "-v", "error", "-i", str(path), "-ac", "1", "-ar", "16000", "-f", "s16le", "-"], capture_output=True, check=True).stdout, np.int16)/32768
def voices():
    """One line of the Captain's, both ways: a bip every three letters, forty-five letters a second, and then somebody saying it."""
    said = sound(ROOT/"Assets/_Project/Audio/Voice/captain_01.ogg"); bip = sound(REF/"old_voice_captain.wav"); line = 'Captain Constraint plants a boot on the bench. "Four tiles, four slots, and rules about both. Lay them out properly and I\'ll let you past."'
    bips = np.zeros(max(len(said), int(len(line)/45*16000)+len(bip))); n = 0
    for i, ch in enumerate(line):
        if ch.isalnum():
            if n % 3 == 0: a = int(i/45*16000); bips[a:a+len(bip)] += bip
            n += 1
    pics = []
    for wave, who, ink in ((bips, old("captain"), (232, 196, 96)), (said, new("captain"), (120, 196, 232))):
        im = Image.new("RGB", (W, H), NIGHT); d = ImageDraw.Draw(im); n = 84; x0, step = 268, 8; every = np.array_split(wave[:len(bips)], n); loud = np.array([np.abs(e).max() for e in every]); loud = loud/loud.max()
        for i, v in enumerate(loud): h = max(4, round(v*190/4)*4); d.rectangle((x0+i*step, H//2-h, x0+i*step+5, H//2+h-1), fill=ink)
        stand(im, who, 138, 392, 13 if who.width == 16 else 6); pics.append(im)
    return pics

PAIRS = dict(door=lambda: (still("2026-11-30_title"), still("2026-12-24_title")), study=lambda: (still("2026-11-30_study"), still("2026-12-24_study")), sheet=sheet, cast=cast,
    lamps=lambda: (still("2026-12-19_backstage"), still("2026-12-24_backstage")), rug=rug, phone=phone, dogs=lambda: (still("2026-12-19_dogs"), still("2026-12-24_dogs")), voices=voices)

if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True); total = 0; look = Image.new("RGB", (W*3//2, H*9//2//1)); TW, TH = 48, 30; thumbs = Image.new("RGB", (TW*3, TH*3))
    for i, n in enumerate(ORDER):
        a, b = PAIRS[n]()
        for tag, im in (("then", a), ("now", b)): p = OUT/f"{n}_{tag}.bytes"; im.save(p, "JPEG", quality=86, optimize=True, subsampling=0 if n in ("cast", "voices") else 2); total += p.stat().st_size
        # On the wall it is one picture, half of each, with a gold line down the middle.
        if n in ("study", "lamps", "rug"): a, b = (q.crop((240, 0, 960, 450)).resize((W, H), Image.LANCZOS) for q in (a, b))       # the notebook is the brightest thing in them, and not what they are of
        c = a.copy(); c.paste(b.crop((W//2, 0, W, H)), (W//2, 0)); t = c.resize((TW, TH), Image.BOX); ImageDraw.Draw(t).line((TW//2, 0, TW//2, TH), fill=(240, 200, 96)); thumbs.paste(t, (i % 3*TW, i//3*TH))
        look.paste(a.resize((W//4*1, H//4)), (i % 3*W//2, i//3*H//4)); look.paste(b.resize((W//4, H//4)), (i % 3*W//2+W//4, i//3*H//4))
    thumbs.save(OUT/"thumbs.png"); look.crop((0, 0, W*3//2, H*3//4)).save("/tmp/gallery_look.png"); print(f"{len(ORDER)} pairs, {total/1e6:.2f} MB")
