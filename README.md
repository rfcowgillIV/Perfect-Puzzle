# The Perfect Puzzle

**[Play it in your browser](https://rfcowgilliv.github.io/Perfect-Puzzle/)** on a computer or a phone. It takes about half an hour.

![The house in the snow, from the title screen](docs/img/title.jpg)

A detective sets out to find the perfect puzzle for his husband, and learns what one is
made of. Each of the six cases teaches one ingredient of a good puzzle. In the last one you
build a puzzle of your own, and a professor who is very hard to please tells you whether it
holds up.

It was made as a Christmas present, and as an experiment in how far one designer can take a
game with an AI as the developer.

## The six cases

![The rooms of the six cases](docs/img/cases.jpg)

| # | Case | What it teaches | How it plays |
|---|------|-----------------|--------------|
| 1 | The Goal | Every puzzle needs a clear goal | Multiple choice. A wrong answer is answered by the clue that rules it out. |
| 2 | The Rules | Constraints are what make it interesting | Arrange the tiles. A failed check names the rule you broke. |
| 3 | The Clues | Clues must connect, and be findable | Deduction, with two witnesses to talk to. |
| 4 | Red Herrings | Misdirection is fair if you can see through it | One of the clues is lying. |
| 5 | The Curve | The next thing should need the last thing | Three rounds, each built on the one before. |
| 6 | The Aha! | A puzzle is five decisions that all have to hold | You make the puzzle. |

There is something after the ending, too, for anybody who asks for it.

## Who did what

- **Freddie** ([@rfcowgillIV](https://github.com/rfcowgillIV)) designed and directed it, play-tested it, and is every voice in it: he recorded 61 lines, and the rest were made from those with his say-so.
- **Claude** (Anthropic) wrote the code, the art and room generators and the build pipeline, to his direction.
- **ChatGPT** composed the ten scene themes.

Third-party sounds and fonts are few, and all of them are listed in [CREDITS.md](CREDITS.md).

## How it is put together

**The whole game is rebuilt from source.** The rooms, characters, small art, sound effects and
every scene come out of scripts, so any change is a diff that can be read and undone.

- `Tools/` draws and builds: the rooms as real geometry with hand-painted pixel textures, the
  cast at 32 by 40 pixels, the dogs' eighty-odd poses, the sound effects.
- `Assets/_Project/Scripts/Editor/` turns all of that into Unity scenes. *Perfect Puzzle > Build All Scenes* does the lot.
- `Assets/_Project/Scripts/Runtime/` is the game.

**The puzzles are checked by machine.** Every build proves that each case has exactly one
answer. It also checks that Case 4's false clue really does mislead, because a red herring that
fools nobody is a different kind of bug. For Case 6 it tries all 455 combinations of suspects,
clues and culprit, and fails if a player could no longer make a good one.

**Every push to `main` is built, checked and published** by GitHub Actions.

## Running it yourself

Open the project in Unity 6.3 LTS and press Play on `Assets/_Project/Scenes/Title.unity`.

Tap where you want to go, and tap a person or a clue. On a keyboard, use WASD or the arrow keys
to walk and E to talk or examine.

## More

- [DECISIONS.md](DECISIONS.md): what changed along the way, and why
- [The design plan in Figma](https://www.figma.com/design/Fv8GDhmVfkO1QBeN4T9R6B)
