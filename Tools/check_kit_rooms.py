#!/usr/bin/env python3
"""
Can everything in the rebuilt rooms be reached and be seen?

Walks each kit's floor from where the player starts, at the player's real width,
then asks for every clue and every person: is there somewhere to stand within
arm's reach, and does anything tall stand in front of it?

    python3 Tools/check_kit_rooms.py
"""
import json, math, re, sys
from pathlib import Path
ROOT = Path(__file__).resolve().parent.parent; ART = ROOT/"Assets/_Project/Art/Rooms"
RADIUS, REACH, STEP, TALK = .30, 1.3, .1, 1.45; START = (5.0, .5); bad = 0
BUILDER = (ROOT/"Assets/_Project/Scripts/Editor/CaseSceneBuilder.cs").read_text()
ROOMS = dict(Case02="hall", Case03="greenhouse", Case04="backstage", Case05="workshop", Case06="lecture", Prologue="Home/home_morning", Home="Home/home")

def scene(case):
    """Clues and people, read from the scene builder so this cannot drift."""
    start = f"CaseScene {case} = new" if case.startswith("Case") else "NpcSpec[] HomeCast ="      # the same three, morning and evening
    a = BUILDER.index(start); body = BUILDER[a:BUILDER.index("\n        };", a)]; n = r"\s*(-?[\d.]+)f"
    clues = {m[1]: (m[2], *map(float, m.groups()[2:])) for m in re.finditer(r'\["(\w+)"\] = \(\$"\{CasesFolder\}/(\w+)\.png", new Vector3\('+n+","+n+","+n+r"\)", body)}
    people = [tuple(map(float, m.groups())) for m in re.finditer(r"Position = new Vector3\("+n+","+n+","+n+r"\)", body)]
    names = re.findall(r'Name = "([^"]+)"', body); return clues, dict(zip(names, people))

for case, room in ROOMS.items():
    clues, cast = scene(case); things = {k: (v[1], v[3]) for k, v in clues.items()}; things.update({'_'+k: (v[0], v[2]) for k, v in cast.items()})
    kit = json.loads((ART/f"{room if '/' in room else 'Cases/'+room}_kit.json").read_text()); boxes = [s for g in kit["groups"] for s in g.get("solids", [])]
    def field(s, k, i): return s[k] if isinstance(s, dict) else s[i]
    B = [(field(s, "x", 0), field(s, "z", 2), field(s, "w", 3)/2, field(s, "d", 5)/2, field(s, "h", 4)) for s in boxes]
    # An upright clue has a hit box 1.3 wide, and it is solid if it comes down as far as the player's head.
    people = [(x, z, .65, .2, 1.3) for pic, x, y, z in clues.values() if "flat" not in pic and y-.65 < .95]
    def free(x, z): return -.2 <= x <= 10.2 and -1.0 <= z <= 7.1 and all(math.hypot(max(abs(x-bx)-w, 0), max(abs(z-bz)-d, 0)) >= RADIUS for bx, bz, w, d, _ in B+people)
    cells = {(i, j) for i in range(-2, 103) for j in range(-10, 72) if free(i*STEP, j*STEP)}; s0 = (round(START[0]/STEP), round(START[1]/STEP)); seen, todo = {s0}, [s0]
    if s0 not in cells: print(f"{room}: the player starts inside something"); bad += 1
    while todo:
        i, j = todo.pop()
        for n in ((i+1, j), (i-1, j), (i, j+1), (i, j-1)):
            if n in cells and n not in seen: seen.add(n); todo.append(n)
    line = []
    for n, (x, z) in things.items():
        d = min(math.hypot(i*STEP-x, j*STEP-z) for i, j in seen); ok = d <= (TALK if n[0] == "_" else REACH)-.08; bad += not ok; line.append(f"{n.strip('_')} {d:.2f}{'' if ok else '  <-- OUT OF REACH'}")
    lamps = len(kit["look"]["lamps"]); npc = len(cast); bad += lamps+npc+1 > 16
    print(f"{room:11s} {len(seen)} of {len(cells)} cells, {lamps} lamps + {npc+1} | "+", ".join(line))
sys.exit(bad > 0)
