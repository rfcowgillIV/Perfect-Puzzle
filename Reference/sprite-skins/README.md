# Sprite reference art

Generated 15 Dec 2026 with `gemini-3.1-flash-image` (the Nano Banana 2 generation)
via the Figma MCP, from prompts locked to the game's own palette.

- `cast-in-game-now.png` — the eleven 16x16 sprites currently in the game, for comparison.
- `brandon-pixel.png` — Brandon alone. Came back in a pixel-art style.
- `cast-sheet-1.png` — detective, Gola, Captain, Clue, Clue-ette.
- `cast-sheet-2.png` — Madame Misdirection, Dial, Professor Aha, Ollie, Rufus.

**These are reference art, not sprites.** Measured: 31,579 distinct colours, and the
most common gap between colour changes is 1 pixel, so the image is not on a pixel grid
at all - it only reads as pixel art at thumbnail size. Downsampling it to 16x16 against
the game palette produces mush (see the conversion test in the Dec 15 chat). The
palette also drifted: skin came back #F2CFA9 where #F0D0AE was asked for.

Note the two cast sheets match each other but NOT `brandon-pixel.png` - style
consistency held within a call and broke between calls. Any real cast would need to
come from one generation, or be hand-authored to a single spec.

Kept here rather than under `Assets/` so Unity does not import them.
