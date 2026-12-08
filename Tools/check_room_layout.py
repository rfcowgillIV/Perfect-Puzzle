#!/usr/bin/env python3
"""
Checks room props against each case's clues, NPCs and the player's start.

Why this exists: a prop sitting on top of a floor clue hides a thing the
player has to find, and the puzzle quietly becomes unsolvable-looking. That
failure is invisible in code and only obvious once you are standing in the
room. This script makes it visible without opening Unity, which matters
because the rooms are authored as numbers in a C# file.

It is a geometry check, not a taste check. It cannot tell you a room looks
good; it can tell you nothing is buried under anything else.

    python3 Tools/check_room_layout.py

Exits non-zero if it finds anything, so CI can run it without Unity or a
licence - unlike every other check in this project.
"""
import math
import re
import sys
from pathlib import Path

BUILDER = Path(__file__).resolve().parent.parent / \
    "Assets/_Project/Scripts/Editor/CaseSceneBuilder.cs"

CASE_ROOM = {"Case01": "Study", "Case02": "DrillHall",
             "Case03": "Greenhouse", "Case04": "Backstage",
             "Case05": "Workshop", "Case06": "Lecture"}

PROP_MIN = 0.85   # closer than this and two props visibly interpenetrate
CLUE_MIN = 1.00   # closer than this and a prop can hide a floor clue

# Pairs that are meant to be touching. Each needs a reason, because an
# exemption without one is just a disabled test.
ALLOWED = {
    # Madame's reflection stands in the dressing mirror. That is the point:
    # the clue that breaks the case comes from the mirror, so she has to be
    # in it, and her candles have to be beside it.
    ("Backstage", "DressingMirror", "NPC"),
    ("Backstage", "MirrorCandles", "NPC"),
    # A leaning stack of crates. Backstage is where things get dumped, and
    # crates placed politely apart would read as a shop display.
    ("Backstage", "Crate_a", "Crate_b"),
    ("Backstage", "Crate_b", "Crate_a"),
}


SCRIPTS = Path(__file__).resolve().parent.parent / "Assets/_Project/Scripts"


def check_braces() -> list:
    """Catch a scripted edit that dropped or doubled a brace.

    Every edit to these files is made by a script applying string
    replacements, and twice now one has landed mid-block and left the file
    one brace out. Unity reports that as `CS1022: Type or namespace
    definition, or end-of-file expected` at the LAST line of the file,
    which points nowhere near the actual damage - and only after a pull,
    a refresh and a twenty-second recompile on the other machine.

    Counting braces is crude: it cannot see a brace inside a string or a
    comment, and it would miss two errors that cancel out. It does not
    need to be clever. It needs to run in a tenth of a second and catch
    the one mistake that actually happens.
    """
    issues = []
    for f in sorted(SCRIPTS.rglob("*.cs")):
        text = f.read_text()
        opened, closed = text.count("{"), text.count("}")
        if opened != closed:
            issues.append(
                f"[braces] {f.relative_to(SCRIPTS)}: {opened} open, {closed} close "
                f"({opened - closed:+d})")
    return issues


def main() -> int:
    src = BUILDER.read_text()

    rooms = {}
    for name in CASE_ROOM.values():
        m = re.search(rf"RoomStyle {name} => _\w+ \?\?= new RoomStyle\s*\{{(.*?)\n        \}};",
                      src, re.S)
        if not m:
            print(f"!! could not find the {name} room block")
            return 2
        rooms[name] = [
            (mm.group(5), float(mm.group(2)), float(mm.group(3)), int(mm.group(4)))
            for mm in re.finditer(
                r'PlaceUpright\(room,\s*(\w+),\s*([-\d.]+)f?,\s*([-\d.]+)f?,\s*(\d+),\s*"([^"]+)"',
                m.group(1))
        ]

    fixed = {}
    for case, room in CASE_ROOM.items():
        m = re.search(rf"CaseScene {case} = new CaseScene(.*?)\n        \}};", src, re.S)
        blk = m.group(1)
        pts = [(mm.group(1), float(mm.group(2)), float(mm.group(4)), float(mm.group(3)))
               for mm in re.finditer(
                   r'\["(\w+)"\]\s*=\s*\(\w+,\s*new Vector3\(([-\d.]+)f?,\s*([-\d.]+)f?,\s*([-\d.]+)f?\)\)',
                   blk)]
        pts += [("NPC", float(mm.group(1)), float(mm.group(3)), float(mm.group(2)))
                for mm in re.finditer(
                    r'Position = new Vector3\(([-\d.]+)f?,\s*([-\d.]+)f?,\s*([-\d.]+)f?\)', blk)]
        pts.append(("PLAYER_START", 5.0, 0.5, 0.5))
        fixed[room] = pts

    issues = check_braces()
    for room, props in rooms.items():
        for i, a in enumerate(props):
            for b in props[i + 1:]:
                if a[3] != b[3]:        # different shelf height, fine
                    continue
                if (room, a[0], b[0]) in ALLOWED:
                    continue
                d = math.hypot(a[1] - b[1], a[2] - b[2])
                if d < PROP_MIN:
                    issues.append(f"[{room}] props overlap: {a[0]} <-> {b[0]} (d={d:.2f})")

        for nm, x, z, y in props:
            if y != 0:
                continue
            for cn, cx, cz, cy in fixed.get(room, []):
                if cy > 1.0:            # wall-mounted clue, different plane
                    continue
                if (room, nm, cn) in ALLOWED:
                    continue
                d = math.hypot(x - cx, z - cz)
                if d < CLUE_MIN:
                    issues.append(f"[{room}] '{nm}' may hide {cn} (d={d:.2f})")

            if not (-0.6 <= x <= 10.6 and -2.5 <= z <= 7.6):
                issues.append(f"[{room}] '{nm}' is outside the room (x={x}, z={z})")

    total = sum(len(v) for v in rooms.values())
    for line in issues:
        print(line)
    print(f"\n{total} props across {len(rooms)} rooms -> {len(issues)} issue(s)")
    return 1 if issues else 0


if __name__ == "__main__":
    sys.exit(main())
