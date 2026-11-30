# Decision log

What changed, when, and why. This is the raw material for the case study, so
decisions driven by research or playtesting should say which finding drove them.

Format: date - decision - why - what it came from (research, playtest, constraint,
preference).

---

## 2026-11-11 - Unity 6.3 LTS rather than 6.6
Chose 6000.3.28f1 over the newer 6000.6.8f1. LTS gets two years of fixes and stops
the engine changing underneath a project with a deadline. It also matches the
Frogs-N-Logs project, so both can share one editor and one build workflow.
From: constraint.

## 2026-11-11 - Universal 2D template (URP, 2D Renderer)
HD-2D needs URP's 2D lights, bloom and depth of field. The Universal 2D template
ships with the 2D toolchain (Aseprite importer, tilemap extras, sprite shape) and
the Input System already included.
From: constraint.

## 2026-11-11 - Case 2's tile puzzle had two valid solutions
Writing the spec revealed that "green at one end, red not touching blue" is also
satisfied by the mirrored arrangement. Added a fourth rule card ("yellow right of
red") that Captain Constraint produces after the first wrong attempt, which both
fixes the puzzle and jokes about badly specified puzzles.
From: spec review, before any code was written.

## 2026-11-11 - Fairness rules enforced in code, not in review
Rather than trusting a checklist, the five fairness rules are checked by
CaseValidator (Perfect Puzzle > Validate All Cases). It fails a case that has more
than one valid answer, that rules a suspect out with only one clue, that is missing
a hint step, or that has no wrong-answer response naming a contradicting clue.
The Case 2 ambiguity would have been caught by this automatically.
From: the Case 2 spec bug.

## 2026-11-11 - Hints are free
HintTimer offers a hint after a period of being stuck and costs the player nothing.
A hint that costs a resource punishes being stuck, which is the likeliest way to
turn deduction from rewarding into frustrating. Revisit only if the interviews
contradict it.
From: design pillar 2, to be confirmed by research.

## 2026-11-11 - Kenney Roguelike/RPG pack (CC0) as the starting art
Chose Kenney's 16x16 Roguelike/RPG pack over the LPC generator and LimeZu Modern
Interiors. CC0 means no attribution obligations and no share-alike to reason about,
which keeps the credits story clean; it covers interiors, furniture, props and UI,
which is the bulk of the art. The gap is animated characters, which this pack does
not have. If the cast matters more than expected, LimeZu (a couple of dollars) buys
interiors and matching characters in one consistent style - mixing Kenney's 16px
tiles with LPC's 64px characters would look wrong.
From: licence comparison; art is explicitly swappable later.

## 2026-11-11 - Pixel-art import settings enforced by code
PixelArtImportSettings (an AssetPostprocessor) forces point filtering, no
compression, no mipmaps and 16 pixels per unit on everything under
Assets/_Project/Art. Unity's defaults (bilinear, compressed, 100 PPU) make pixel art
blurry, and relying on people to remember per-texture settings does not scale.
One world unit = one tile, which keeps positioning maths simple.
From: constraint.

## 2026-11-11 - Look test v1: URP 2D lighting works, but this is not HD-2D yet
Built LookTest.unity from script (Perfect Puzzle > Build Look Test Scene): a wood
floor, back wall with windows and a door, a rug, props, and five 2D lights over a
dim cool global light, with bloom, vignette and colour grading.

What works: the warm pools from the fireplace and candles read strongly against the
cool ambient, bloom on the flames looks right, and the vignette frames the room.
The lighting half of the HD-2D look is solved on the 2D renderer.

What does not: the scene still reads as flat top-down, because everything lies on
one plane. True HD-2D depth (sprites standing up, a receding floor, tilt-shift blur)
needs a perspective camera and sprites in 3D space. Also confirmed: URP's 2D Renderer
has no depth buffer, so Depth of Field does nothing here - it is deliberately absent
from the post-process profile.

Open: build look test v2 with a perspective camera and billboarded sprites, and
compare. If v2 is not clearly better, stay on 2D - it is simpler and already looks
good.
From: look test, 2026-11-11.

## 2026-11-11 - 4K output confirmed as a target; reference resolution 320x180
320x180 divides into every common display size by a whole number: x6 = 1080p,
x8 = 1440p, x12 = 4K. Pixels stay perfectly square at 4K with no blur and no
uneven pixel sizes, so 4K costs nothing. 4K does not add detail - a 16x16 tile is
still 16 pixels - and the chunky art style is a deliberate, accepted choice.
From: user requirement.

## 2026-11-11 - 30fps and 60fps modes
DisplaySettings provides 30 / 60 / uncapped, saved in PlayerPrefs and applied at
startup by DisplayBootstrap. vSync is switched off because Unity ignores
targetFrameRate while vSync is on and instead locks to a whole fraction of the
refresh rate, which silently gives 72fps on a 144Hz panel instead of 60.
From: user requirement.

## 2026-11-11 - HDR colour grading enabled
UniversalRP.asset had supportsHDR on but m_ColorGradingMode set to LDR, which clips
bright pixels (candle flames, fireplace) before tonemapping. Switched to HDR so the
bloom on light sources resolves properly. Matters more at 4K where those highlights
are large on screen.
From: foundation review.

## 2026-11-11 - Look test v2 (3D) is clearly better than v1 (flat)
Same tiles, same lights, different arrangement: floor sprites laid flat, walls and
props standing upright, perspective camera tilted 34 degrees down, sprites sorted by
real distance (TransparencySortMode.Perspective). The room reads as a lit diorama
instead of a top-down map - the floor recedes, side walls frame the view, and light
pools fall across a surface with depth.

Costs of v2, both real:
- Pixel-perfect snapping is gone. A perspective camera cannot keep every sprite
  aligned to the screen pixel grid, so pixels are no longer uniformly square. This
  is the central trade of HD-2D and the reason the Pixel Perfect Camera is absent
  from this scene.
- Props read small. 16x16 sprites standing upright in a room this size look like
  toys; a real pass needs taller multi-tile props or scaled-up sprites.

Still missing: depth of field. URP's 2D Renderer has no depth buffer. Getting the
tilt-shift blur means moving to the 3D renderer with lit materials, which is a
bigger change and should only happen once the arrangement is settled.

Recommendation: build on v2.
From: look test v2, 2026-11-11.

## 2026-11-13 - Puzzle types split out of CaseDefinition
Cases 1, 2 and 3 teach different concepts and need different puzzle shapes, so the
puzzle is now its own asset: DeductionPuzzle (suspects eliminated by clues),
MultipleChoicePuzzle (pick the goal) and ArrangementPuzzle (order under
constraints). CaseDefinition owns what every case shares - clues, hint ladder,
pacing - and delegates correctness to the puzzle. Clue eliminations now name an id,
which may be a suspect or an option.
From: hit the gap while authoring Case 1 against a suspect-shaped model.

## 2026-11-13 - The validator caught the Case 2 bug a SECOND time
ArrangementPuzzle brute-forces every ordering and counts how many satisfy all the
constraints. Case 2 has four tiles, so 24 permutations.

Round 1 (Nov 11): the original rules - green at an end, red not next to blue - were
satisfied by the mirror image too. Caught by writing the spec out by hand.

Round 2 (today): the hand-written fix added "yellow left of blue" to kill the
mirror. The validator ran it and reported TWO valid arrangements anyway:
green-red-yellow-blue and red-yellow-blue-green. Killing the mirror was not enough,
because green could still sit at the far end with a different order behind it. That
was missed by a careful human twice and found by the checker immediately.

Real fix: pin green to the LEFT end (AtPosition 0) rather than either end. One
arrangement remains. Both cases now pass.

The lesson is the one the game is about: a rule set that looks unambiguous usually
is not, and the only reliable way to know is to enumerate.
From: running the validator on real data.

## 2026-11-24 - The empty-study bug was load ORDER, not data

Case 1's scene built with zero clue objects for over a week. Five earlier fixes all
failed because they assumed the data was wrong. It never was: the YAML on disk had
three correct GUIDs the whole time, and loading any clue directly by path worked.

The actual sequence in Build() was:

  1. LoadCase()  - clue references resolve fine
  2. EditorSceneManager.NewScene(...)
  3. BuildClues() - every clue is null

Opening a scene unloads assets nothing references any more. A Clue loaded one line
earlier is exactly that: nothing in a scene points at it yet. Step 2 destroyed all
three, and a destroyed UnityEngine.Object compares equal to null, so step 3 skipped
them. The giveaway was sitting in the log the whole time - "Unloading 54 unused
Assets" between the two.

Fix: load after NewScene, never before.

What actually cost the week was not the bug but the silence. The clue loop was
written as `if (clue == null || !placements.TryGetValue(...))` with the warning
guarded by `if (clue != null)` - so the one failure that was happening was the one
case that logged nothing at all. It now logs an error, and a build that places no
clues reports an error instead of a cheerful success message.

Rule going forward: a skipped item in a content-building loop always says why.
From: finally reading the editor log instead of the console, and checking the
assumption instead of inheriting it.

## 2026-11-24 - Gola is a character in the room, not a popup

The dialogue panel used to open by itself the moment the last clue was collected.
Gola is now an actual NPC stood beside the desk: he bobs, turns to watch you, and
you press E to talk to him. The question only gets asked when you go and ask for it.

He does not wander. Each cast member personifies one ingredient of a good puzzle and
the player needs to find the same person in the same place twice; a character who
strolls off mid-case reads as a bug, not as life.

Turning up early is worth something - he says how many things you still have not
looked at rather than repeating one stock line.

Placement is fussier than it looks. At z=-1.4 he was in front of the room and below
the camera; next to the candle at (7.5, 2.5) the glow blew out his red waistcoat and
the candle sprite cut across his flag. He sits at (6.8, 4.3) in the desk lamp's pool
of light. Gold is reserved for him so the flag reads as "the goal" at a glance.
From: building it and looking at it, twice.

## 2026-11-24 - Arrangement puzzles: swap tiles, and check the rules not the answer

Case 2 needed a second way to present a puzzle, so CaseRunner now switches on the
puzzle type instead of assuming multiple choice, and ArrangementBoard presents the
tiles.

Click a tile, click another, they swap. Dragging would feel more tactile, but
swapping cannot produce an invalid board, has no failure mode on a trackpad, and
costs the same number of actions. The puzzle is the constraints, not the mousework.

Correctness is decided by the CONSTRAINTS, not by comparing against the authored
`solution` array. The validator already proves exactly one arrangement satisfies
them, so the two are equivalent - and checking the rules means a player who gets
there by reasoning the author did not picture is still right. A wrong check names
the rule that was broken, in the Captain's own wording: same fairness contract as
every other case, never a bare "no".

The opening board is deliberately wrong and deterministic (reverse the item order,
rotate if the reverse happens to be legal). Reproducible scenes mean a screenshot
of one is evidence.

Two things moved from code into data while doing this: `question` and `solvedLine`
now live on PuzzleDefinition. CaseRunner had Gola's victory line hardcoded in it,
which is nonsense in a class that is supposed to present any case.
From: building the second puzzle type and finding what case 1 had baked in.

## 2026-11-24 - One scene builder, a spec per case

Case01SceneBuilder became CaseSceneBuilder. Everything that differs between cases
- case asset path, scene path, where each clue sits, which character is in the
room - is a CaseScene record; the room, lighting, camera, player and UI are shared.
Adding Case 3 should be a dozen lines rather than another 700-line file.

Known shortcut: Case 2 currently borrows Case 1's study as its room. The Captain
should have his own post, and the props belong in the spec too. Recorded here so it
is a decision and not a thing we forgot.

Known divergence: the fourth rule card is written as "Produced after your first
wrong attempt" - the Captain withholding a rule is the story beat of the case - but
the scene places all four in the room from the start. Withholding it for real needs
the notebook to stop treating every required clue as a precondition for attempting
the puzzle, or the case deadlocks. Worth doing; not done yet.

## 2026-11-24 - Captain Constraint is drawn as Gola's opposite

Tall where Gola is squat, navy and brass where Gola is red and gold, rigid where
Gola bustles, white moustache against Gola's brown, and a measuring rule held like
a sword against Gola's finish-flag. At 16 pixels you cannot rely on a face, so the
cast has to be separable by silhouette and palette alone.

His graduations are drawn ON the rule rather than poking out of it - as spurs they
read as the rungs of a ladder. His shako starts at y=1, not y=0, because the bob
frames shift everything up a pixel and the top of his hat was being cut off.
From: generating him, looking at the sheet, and fixing what was wrong with it.

## 2026-11-24 - Two bugs that only playing the game could find

Playing Case 2 end to end turned up two things no amount of reading the code
would have shown.

**Reach is a floor distance, not a 3D one.** The corkboard note hangs about two
units up a wall. Measured in 3D that put it outside the 1.3-unit examine radius
even with the detective standing directly underneath it, so wall-mounted clues
could only ever be collected by clicking them - walking up and pressing E silently
did nothing. He cannot jump, so height has no business being part of "can I reach
this". Proximity now ignores Y.

Case 1 had this too. It was invisible because a human player reaches for the mouse
without thinking about it.

**The camera stopped following a third of the way up the room.** CameraFollow's far
clamp was 2 in a room 8 deep, so walking to the back wall carried the detective off
the top of the screen. It is now RoomDepth - 4, which is as far as it can go before
the view starts showing the empty space above the back wall.

Worth recording how these surfaced: both were found by walking the case the way a
player would, not by testing a function. The empty-study bug earlier the same day
was the opposite - invisible while playing, obvious in the log. Neither kind of
looking substitutes for the other.

## 2026-11-25 - Case 2 plays end to end, and three more bugs playing found

Both cases now run start to finish. Case 1: three clues, a wrong answer that gets
rebutted by name, then solved. Case 2: four rule cards, the Captain's tile row,
a rejected check that names the broken rule, then solved.

Three fixes, all found by watching the screen rather than reading code:

**The prompt named Gola in every case.** "Gola is waiting by the desk" was a
literal string in CaseRunner, so Case 2 sent the player to someone who was not in
the room. CaseRunner now holds a reference to the case's own character and uses
their name. Second time this class has been caught knowing about Case 1
specifically; the first was the victory line.

**The solved message overlapped the rules list.** The dialogue panel kept its
authored height while its contents grew. It now has a ContentSizeFitter and grows
upward from its bottom pivot.

**A greyed-out Check button next to a finished puzzle** reads as something you
failed to press, so it is hidden rather than disabled once the row is right.

Note for anyone automating a playtest: synthetic mouse clicks do not reach the new
Input System's world raycast, so clues cannot be collected by clicking from a
script - but uGUI buttons DO receive them, so the dialogue and tile board are
clickable. Keyboard works throughout. A debug "collect all clues" key would make
this much less tedious.

## 2026-11-25 - Case 3, and testimony that lives in a conversation

All three puzzle types are now playable: multiple choice (Case 1), arrangement
(Case 2) and deduction (Case 3). Every case can be finished start to finish.

**The accusation board shows every suspect's facts at once.** Hiding them behind
a click would make the player re-open cards to compare three descriptions against
five clues, which is memory work, not deduction. A wrong accusation strikes that
suspect off and prints the authored line naming the clue that clears them, so a
wrong guess narrows the case rather than ending it - the same contract as the
other two puzzle types.

**Two of Case 3's clues are carried by characters, not lying on tables.** The
spec always said "Talk to Clue" and "Talk to Clue-ette" under `foundWhere`; the
scene now honours that. NpcController can hold a clue and hand it over the first
time you talk to them, and a character can both give a clue and ask the question -
Clue-ette gives her testimony on the first conversation and puts the accusation on
the second. A case's room is now a list of characters rather than exactly one.

**A layout bug worth remembering.** The suspect cards were first built with
MakeButton, which puts a ContentSizeFitter on its label. That is right for a
one-word tile and wrong for a paragraph: the text grew straight out through the
top and bottom of the card and collided with the question above it. The cards are
now built by their own helper, with the label stretched to the card and set to
Truncate rather than Overflow. Also: a HorizontalLayoutGroup ignores its children's
LayoutElement widths unless childControlWidth is true, which is why every card
first appeared at the default 100x100.

Cast design note: Clue and Clue-ette are deliberately a matched pair - same build,
same magnifying glass, different coat - because they hold half the testimony each.
That is the opposite of Gola and the Captain, who are built to be told apart at a
glance. Five characters now span a readable height range rather than two sizes.

## 2026-11-25 - It is a game now: title, flow, epilogue, audio

Title -> Case 1 -> Case 2 -> Case 3 -> Epilogue -> Title. GameFlow owns the order
and nothing else knows it. Scenes are referenced by NAME, not build index:
indices silently change meaning when a scene is inserted, and the resulting bug
is "case 2 now starts case 3" rather than anything that looks like a mistake.
"Build All Scenes" writes the build list in play order so it cannot drift.

**Audio is generated by Tools/gen_audio.py**, for the same reasons the characters
are drawn by script: reproducible, reviewable in a diff, original, nothing to
licence. Triangle and sine rather than raw square, with generous release - the
game is cosy, not arcade, and a harsh blip on every clue would wear through in a
minute. The mix is baked into the files rather than set on AudioSources, so the
balance lives in one place: the fanfare you hear three times is the loudest thing
in the game, the footstep you hear constantly sits under everything.

### Three traps worth writing down

**onClick.AddListener from an editor script does nothing.** It adds a RUNTIME
listener, and runtime listeners are not serialised, so the scene saves and the
listener evaporates. The result is a title screen with a button that looks
perfect and does absolutely nothing. Object references DO serialise, so the
builder assigns buttons to a MenuScreen component that wires them in Start -
exactly how CaseRunner already did it for the cases. That is why the cases worked
and the menus did not.

**Every scene needs an AudioListener** or Unity logs "there are no audio
listeners in the scene" every frame and plays nothing. The case cameras were
built by hand and never had one.

**A string replace without an assert is a silent no-op.** The code to reveal the
Continue button was inserted after an anchor that did not exist, so it was never
added at all, and the symptom - a case that solves and then strands you - looked
like a UI bug. Every scripted edit to this project should assert its anchor.

## 2026-11-25 - Dialogue types out, and each character has a voice

Lines now reveal a letter at a time with a short blip every few letters, in a
tone that belongs to one character. Not speech, and not pretending to be: the
player's ear fills that in. Gola is bright and quick, the Captain low and
clipped, Clue and Clue-ette a near-matched pair a little apart, with a plain
narrator tone for lines nobody in particular is speaking.

This was chosen over recorded voice acting as the FIRST step on purpose. It costs
nothing when a line changes, and lines are still changing weekly - Gola's
dialogue has been rewritten three times. Recording now would mean re-recording.
The plan is to record properly once the script stops moving, with the whole cast
voiced by one person and pitch-shifted for range.

Two rules taken from games that get this wrong:

**It must always be skippable.** A player who reads faster than the typewriter,
or who has already read the line, should never be made to wait. E, space or
return completes the line instantly. Keyboard only, deliberately - skipping on
mouse clicks too would mean the click that finishes a line also presses whatever
button is under the cursor.

**Spaces and punctuation do not blip.** Blipping every character produces an even
mechanical buzz; skipping the gaps gives it the rhythm of someone talking. Full
stops and question marks also add a short pause, so a line breathes where a
person reading it aloud would.

Each typewriter gets its own AudioSource rather than sharing the effects source.
A line fires dozens of blips a second and each sets the pitch, so sharing would
detune any clue chime unlucky enough to overlap a line of dialogue.

System messages stay silent and instant. "Added to the notebook: Birthday card"
is a label, not speech, and typing it out would be both slow and faintly absurd.

## 2026-11-30 - CI, so the project can be checked without the Mac

Every push to main now rebuilds every scene from source, validates every case,
and builds for the web - inside a GameCI container, with no Mac involved. The
whole thing is one Unity launch: each launch costs a license activation and
several minutes, so doing it twice would be waste.

This catches exactly the class of bug that has cost this project the most time
and that playing does NOT reveal: a scene that builds with zero clue objects, a
case with two valid answers, a script that stopped compiling. It catches nothing
about whether the game is any good. That still needs a person.

The existing menu items were written for someone watching the console - they
report trouble with Debug.LogError and carry on, which is useless to a build
machine that only sees an exit code. ContinuousIntegration subscribes to the log
and turns any error into a non-zero exit.

Three things learned setting it up:

**Match image names by pattern, never by a fixed suffix.** This is the lesson
already in build-lessons.md from the GameCI 3-to-4 move, applied up front rather
than after a breakage.

**GameCI does not publish an image for every Unity patch release.** The project
is 6000.3.28f1; the published webgl images are 0f1, 10f1 and 29f1. So CI builds
with 29f1 and Unity silently upgrades the project inside the container. Harmless
for a patch bump, but it means CI is not testing quite what the Mac has, so the
workflow prefers an exact match and prints a loud warning when it cannot get
one. Moving the Mac to 29f1 would make them agree.

**GitHub scopes concurrency groups per repository.** The `unity-license` group
stops two Perfect-Puzzle builds overlapping, but does nothing about a
Frogs-N-Logs build running at the same moment and competing for the same license
seat. Both workflows return the seat when they finish, so the usual symptom is a
slow run rather than a failure - but it is the first thing to check if a build
dies on licensing.
