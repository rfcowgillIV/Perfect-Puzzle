#!/usr/bin/env python3
"""
Can he get out of every door of the house, and round to everything in it?

Walks each room on Christmas morning from each of its doors, at his real width,
then asks of everything there is to look at and everybody there is to talk to:
can he get close enough, and is there somewhere to stand where THAT is what the
E key would pick, rather than something beside it?

    python3 Tools/check_house.py
"""
import json, math, re, sys
from pathlib import Path
ROOT = Path(__file__).resolve().parent.parent; S = ROOT/"Assets/_Project/Scripts"
TEXT = (S/"Runtime/HouseText.cs").read_text(); BUILD = (S/"Editor/HouseSceneBuilder.cs").read_text()
R, STEP, REACH, DOOR, IN = .30, .1, 1.9, .62, .8; N = r"\s*(-?[\d.]+)f"; bad = 0
PLACES = "Home Hall Greenhouse Study Backstage Lecture Workshop Library Garden Eve Woods Ring Clock Gallery".split()
LATE = (S/"Runtime/WoodsText.cs").read_text(); TABLE = dict(Eve="Eve", Woods="Woodland", Ring="Ring", Clock="Clock")          # New Year's Eve has a file of its own

def things(place):
    text = LATE if place in TABLE else TEXT; a = text.index(f"private static readonly Thing[] {TABLE.get(place, place)} ="); body = text[a:text.index("\n        };", a)]
    return [(f"stone_{m[1]}", float(m[2]), float(m[3])) for m in re.finditer(r"\bS\((\d+),"+N+","+N, body)]+[(m[1], float(m[2]), float(m[3])) for m in re.finditer(r'T\("(\w+)", "[^"]+",'+N+","+N+",", body)]
def note(place): m = re.search(rf"Place\.{place} => new Vector3\({N},{N},{N}\)", TEXT); return (float(m[1]), float(m[3])-.25) if m else None
def spec(place):
    a = BUILD.index(f"Place = Place.{place},"); b = BUILD.find("new HouseSpec", a); body = BUILD[a:b if b > 0 else BUILD.index("};", a)]; ways = []
    for kind, to, v in re.findall(r"(Left|Right|Back|Front)\(Place\.(\w+), ([\d.]+)f\)", body): v = float(v); ways.append((to, *{"Front": (v, -.45, 0, 1), "Left": (0, v, 1, 0), "Right": (10, v, -1, 0), "Back": (v, 6.75, 0, -1)}[kind]))
    if place == "Library": ways.append(("Home", 5, -.45, 0, 1))
    people = [(m[0] or "Freddie", float(m[1]), float(m[2])) for m in re.findall(r'(?:Hatted\("([^"]+)"[^)]*?|FreddieAt\()(-?[\d.]+)f, (-?[\d.]+)f\)', body)]
    return re.search(r'Kit = "(\w+)"', body)[1], re.search(r'Folder = "(\w+)"', body)[1], ways, people

for place in PLACES+["January"]:
    desk = place == "January"; place = "Home" if desk else place          # the desk is under the window from then on, and in front of it
    kit, folder, ways, people = spec(place); data = json.loads((ROOT/f"Assets/_Project/Art/Rooms/{folder}/{kit}_kit.json").read_text())
    B = [(s["x"], s["z"], s["w"]/2, s["d"]/2) for g in data["groups"] if desk or g["name"] != "Desk" for s in g.get("solids", [])]
    def free(x, z): return -.2 <= x <= 10.2 and -.45 <= z <= 6.95 and all(math.hypot(max(abs(x-bx)-w, 0), max(abs(z-bz)-d, 0)) >= R for bx, bz, w, d in B)
    cells = {(i, j) for i in range(-2, 103) for j in range(-5, 71) if free(i*STEP, j*STEP)}; starts = [("start", 5.0, .6)] if place == "Home" else []
    for to, x, z, dx, dz in ways: k = .4 if to == "Library" else IN; starts.append((f"from {to}", x+dx*k, z+dz*k))
    seen = None
    for name, x, z in starts:
        if not free(x, z): print(f"  {place}: he comes in {name} inside something, at {x:.2f},{z:.2f}"); bad += 1; continue
        s0 = min(cells, key=lambda c: math.hypot(c[0]*STEP-x, c[1]*STEP-z)); got, todo = {s0}, [s0]
        while todo:
            i, j = todo.pop()
            for n in ((i+1, j), (i-1, j), (i, j+1), (i, j-1)):
                if n in cells and n not in got: got.add(n); todo.append(n)
        if seen is not None and got != seen: print(f"  {place}: {name} is cut off from the rest"); bad += 1
        seen = got
    P = [(i*STEP, j*STEP) for i, j in seen]; look = [t for t in things(place) if place != "Home" or t[0] != ("window" if desk else "desk")]+([("note", *note(place))] if note(place) and place != "Library" else [])
    doors = [(f"way_{to}", x, z) for to, x, z, *_ in ways]
    for to, x, z, *_ in ways:
        if min(math.hypot(px-x, pz-z) for px, pz in P) > DOOR-.1: print(f"  {place}: he can't get to the door to {to}"); bad += 1
    def score(kind, d): return d-.5 if kind == "who" else (d if d < 1.15 else d+2.2)
    ALL = [("who", n, x, z, REACH) for n, x, z in people]+[("thing", n, x, z, REACH) for n, x, z in look]+[("thing", n, x, z, .95) for n, x, z in doors]
    for kind, n, x, z, reach in ALL:
        near = min(math.hypot(px-x, pz-z) for px, pz in P)
        if near > min(reach, 1.15)-.05 and not n.startswith("way_"): print(f"  {place}: {n} is {near:.2f} from anywhere he can stand"); bad += 1
        wins = 0
        for px, pz in P:
            d = math.hypot(px-x, pz-z)
            if d > min(reach, 1.6): continue
            mine = score(kind, d)
            if all(m == n or math.hypot(px-a, pz-b) > r2 or score(k2, math.hypot(px-a, pz-b)) > mine for k2, m, a, b, r2 in ALL): wins += 1
        if wins < 6 and not n.startswith("way_"): print(f"  {place}: only {wins} places to stand where E means {n}"); bad += 1
    lamps = len(data["look"]["lamps"])+1+(place in TABLE)+(0 if place == "Library" else len(people)); bad += lamps > 16
    print(f"{'January' if desk else place:10s} {len(seen)} of {len(cells)} cells, {len(ways)} doors, {len(people)} people, {len(look)} things, {lamps} lamps")
sys.exit(bad > 0)
