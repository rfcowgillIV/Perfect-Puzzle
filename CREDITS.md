# Credits

Every third-party asset used in this project is listed here, with its author,
licence and source. Assets are added to this file at the moment they are
downloaded, not later.

Licence rules for this project:
- CC0 / public domain preferred (credited anyway)
- CC-BY acceptable with attribution here and in the in-game credits roll
- Not used: non-commercial licences, unclear licences, or "free to use" with no
  licence stated

## Art
- **Roguelike/RPG pack (1,700+ tiles)** - Kenney Vleugels (Kenney.nl), with help from
  Lynn Evers - **CC0 1.0 Universal** - https://kenney.nl/assets/roguelike-rpg-pack -
  used for: interior tiles, furniture, props and UI panels.
  16x16 tiles, 1px margin. Downloaded 2026-11-11. Licence confirmed on kenney.nl and
  in the pack's own License.txt. Attribution is not required by CC0; we credit anyway.

## Audio
<!-- - Track or sound name - Author - Licence - URL - used for: what -->
- **Chihuahua Barks** - Mewsel - **CC0 1.0** - https://freesound.org/people/Mewsel/sounds/208030/ -
  used for: Ollie. Downloaded 2026-12-23.
- **Dog barking and growling.wav** (a male Jack Russell) - GH0STY_XD - **CC0 1.0** -
  https://freesound.org/people/GH0STY_XD/sounds/594343/ - used for: Rufus. Downloaded 2026-12-23.
- **R24-17-Fast Dog Panting.wav** - craigsmith - **CC0 1.0** -
  https://freesound.org/people/craigsmith/sounds/479640/ - used for: both of them, being petted or
  worn out. Downloaded 2026-12-23.

  All three were cut from Freesound's public previews by `Tools/dogs/install_barks.py`. CC0 does not
  ask for attribution; we credit anyway.

## Voices
Every voice is Freddie's. He recorded 61 lines. The others were made from those recordings, at his
request, with **Chatterbox** (Resemble AI, MIT licence, https://github.com/resemble-ai/chatterbox),
run on the build machine and nowhere else. `Assets/_Project/Data/Voice/voice_lines.tsv` marks each
of those lines "made", and Chatterbox puts an inaudible watermark in the sound that says the same.

## Fonts
<!-- - Font name - Author - Licence - URL -->
- **Jersey 20** - SIL Open Font License 1.1 - full text and copyright notice in
  `Assets/_Project/Art/Fonts/Jersey20-OFL.txt` - used for: headings.

## Tools
- Unity 6000.3.28f1, Universal Render Pipeline
- Developed with Claude (Anthropic)

## Generated character art
Detective, Gola Goalsworth, Captain Constraint, Clue and Clue-ette are drawn by
the scripts in `Tools/` (`gen_cast_hd.py` for everybody, `gen_dogs_hd.py` for what the
dogs get up to, and the earlier small sheets). Original to this project, no third-party source.

## Generated audio
The sound effects and the two original tracks are produced by `Tools/gen_audio.py`. The ten
scene themes were composed with ChatGPT; its script is in `Tools/soundtrack/`. Original to this
project, no third-party source and no licence to track. The barks are listed above.
