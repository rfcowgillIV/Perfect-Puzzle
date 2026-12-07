using System.IO;
using PerfectPuzzle.Cases;
using UnityEditor;
using UnityEngine;

namespace PerfectPuzzle.EditorTools
{
    /// <summary>
    /// Creates Case 5 "The Difficulty Curve" - Dial's workshop.
    ///
    /// The obvious reading of "a case about difficulty" is to make this case
    /// harder than the last one, which teaches nothing: the player already knows
    /// cases get harder, because they have been getting harder for four cases.
    ///
    /// Every case so far teaches its ingredient by BEING it. Case 2 is about
    /// rules and happens in a room where everything is square and paired; Case 4
    /// teaches red herrings by lying to the player's face. So Case 5 is not a
    /// hard case. It is a case the player feels a ramp inside: three short rounds
    /// in one room, with Dial adjusting the case between them because he is a
    /// gauge and reading you is what he does.
    ///
    ///   Round 1  a choice      - trivial, under fifteen seconds
    ///   Round 2  an arrangement - a minute
    ///   Round 3  a deduction    - needs what rounds 1 and 2 proved
    ///
    /// The lesson lands in the gaps, not in any round. It also quietly recaps all
    /// three puzzle types right before the finale, which is what a penultimate
    /// level is for.
    ///
    /// THE STRUCTURAL POINT, and the thing the validator holds this case to:
    /// round 3 must be UNSOLVABLE without rounds 1 and 2. Tare is the suspect
    /// that only the awarded clues rule out - take them away and both Tare and
    /// Nim survive, so the case is ambiguous rather than merely less redundant.
    /// Without that, three rounds are three puzzles sharing a room and the ramp
    /// is decorative. CaseValidator.ValidateRounds checks it by stripping the
    /// awarded clues and asking round 3 to validate itself.
    ///
    /// Perfect Puzzle > Author Case 5 (The Curve)
    /// </summary>
    public static class Case05Authoring
    {
        private const string Folder = "Assets/_Project/Data/Cases/Case05";

        [MenuItem("Perfect Puzzle/Author Case 5 (The Curve)")]
        public static void Author()
        {
            Directory.CreateDirectory(Folder);

            // ---------- the cast ----------
            Suspect nim = MakeSuspect("nim", "Nim",
                "Dial's steadiest hand. Works in brass, keeps the fine pick in her apron " +
                "rather than on the rack, and sets a dial to whatever the log says.");
            Suspect baskett = MakeSuspect("baskett", "Baskett",
                "Big, cheerful, works exclusively in steel. \"Brass blunts me.\" Spent " +
                "Tuesday on the welded box, which is the only thing in the log under his name.");
            Suspect quillon = MakeSuspect("quillon", "Quillon",
                "Has never touched a fine pick in his life and is rather proud of it. " +
                "Also away all week, a fact he mentions roughly every four minutes.");
            Suspect tare = MakeSuspect("tare", "Tare",
                "Builds beautiful boxes with no dials on them at all, and sets anything " +
                "that does have a dial to seven. \"Seven's lucky. Four isn't.\"");

            // ---------- clues found in the room ----------
            // Six, each required, so the player sweeps the workshop before Dial
            // will start. Four of them rule out Baskett and Quillon twice over,
            // which is the redundancy rule: missing one clue must never make the
            // case unsolvable.
            //
            // The other two are the tray and the welded box, and they exist
            // because the project's fairness rule says every wrong answer is
            // ruled out by a clue the player has read - including in a round
            // that is meant to be free. Round 1 could have leaned on the player
            // remembering Case 1, and it still does, but Case 5 does not get to
            // be the one case that quietly exempts itself from the rule. They
            // make the round freer, not harder: the player examines three boxes
            // and is then asked which of the three is a puzzle.
            //
            // Note these could NOT be folded into the clues that rule out
            // suspects. An `eliminates` array naming both a suspect id and an
            // option id makes the deduction validator report the option id as an
            // unknown suspect - correctly, since that check is what catches a
            // typo in a suspect name.
            Clue emptyTray = MakeClue("empty_tray", "An open tray",
                "A shallow tray, open to the room, with nothing whatsoever in it. Nothing to " +
                "find, nothing to move, nothing to do.",
                ClueKind.Observation, "Left end of the bench", new[] { "tray" });

            Clue weldedBox = MakeClue("welded_box", "A welded box",
                "A box with its seam welded right the way round. No lid, no slot, no catch, " +
                "no way in at all.",
                ClueKind.Physical, "Middle of the bench", new[] { "welded" });

            Clue logbook = MakeClue("logbook", "The calibration log",
                "Dial's log, a column per day. Baskett's name appears once, beside Tuesday, " +
                "and Tuesday's entry reads: WELDED BOX - NO MECHANISM - SCRAP.",
                ClueKind.Document, "Open on the bench", new[] { "baskett" });

            Clue shavings = MakeClue("shavings", "Brass shavings",
                "A drift of brass curls under the left stool, fresh enough to still be bright. " +
                "Baskett works in steel and says brass blunts him.",
                ClueKind.Physical, "Under the left stool", new[] { "baskett" });

            Clue toolRack = MakeClue("tool_rack", "A gap in the rack",
                "Every tool is in its place but one: the fine pick. Quillon has never used a " +
                "fine pick and tells people so.",
                ClueKind.Observation, "The tool rack by the door", new[] { "quillon" });

            Clue benchNote = MakeClue("bench_note", "A note in the margin",
                "Pencilled sideways down the edge of the log, in Dial's hand: \"Q. away all " +
                "week. Stop asking.\"",
                ClueKind.Document, "The margin of the log", new[] { "quillon" });

            // ---------- clues the rounds hand over ----------
            // These are real evidence and count in the deduction, but they are
            // not in the room: they are what solving rounds 1 and 2 PROVES. Both
            // rule out Tare, and nothing else does, which is what makes round 3
            // depend on the two rounds before it.
            Clue theBox = MakeClue("the_box", "Which box it is",
                "The only real puzzle on the bench is the third one: a dial, a slot and a " +
                "catch. Tare builds beautiful boxes and has never once put a dial on any of them.",
                ClueKind.Observation, "Proved by setting round one straight", new[] { "tare" },
                awarded: true);

            Clue theSetting = MakeClue("the_setting", "Where the dial rests",
                "Set in the order the log gives, the dial comes to rest at four. Tare sets " +
                "everything to seven. She will tell you why at length.",
                ClueKind.Physical, "Proved by setting the mechanism", new[] { "tare" },
                awarded: true);

            // ---------- round 1: trivial ----------
            // This has to be GENUINELY free, not merely easy. If the player has
            // to think, it reads as filler and the gap to round 2 never opens.
            // It is also a deliberate callback to Case 1: the answer is "the one
            // with a goal you can actually reach".
            var round1 = ScriptableObject.CreateInstance<MultipleChoicePuzzle>();
            round1.question =
                "Dial turns a brass gauge over in his fingers and doesn't look up. \"Three " +
                "things on that bench. Before we go anywhere - which one of them is a puzzle?\"";
            round1.solvedLine =
                "\"Mm.\" The gauge stops turning. \"Too easy. I know. I wanted to see whether " +
                "you still had case one in you.\" He slides the box across the bench. \"Now.\"";
            round1.options = new[]
            {
                new ChoiceOption
                {
                    optionId = "tray",
                    text = "The open tray with nothing in it.",
                    rebuttal = "\"Nothing to find and nothing to do.\" Dial taps the rim. " +
                               "\"No goal. You knew that in the study.\""
                },
                new ChoiceOption
                {
                    optionId = "welded",
                    text = "The box that's been welded shut.",
                    rebuttal = "\"No way in at all.\" He doesn't look up. \"A goal you can't " +
                               "reach isn't a goal. It's a wall with a goal painted on it.\""
                },
                new ChoiceOption
                {
                    optionId = "dialbox",
                    text = "The box with a dial, a slot and a catch."
                }
            };
            round1.correctOptionId = "dialbox";
            round1.grantsClueIds = new[] { "the_box" };
            AssetDatabase.CreateAsset(round1, $"{Folder}/Puzzle_Choice_case05_r1.asset");

            // ---------- round 2: a minute ----------
            // Four parts, three constraints, exactly one order. The constraints
            // are mechanical rather than arbitrary - each one is a reason the
            // mechanism would not work otherwise - because Case 2 already taught
            // rules and this round is standing on that, not re-teaching it.
            var round2 = ScriptableObject.CreateInstance<ArrangementPuzzle>();
            round2.question =
                "\"Set it.\" Dial lays four parts out in a row, out of order. \"Same box. " +
                "The log says how it goes together, and the log is not negotiable.\"";
            round2.solvedLine =
                "The catch drops with a sound like a knuckle cracking. Dial reads the dial " +
                "without touching it. \"Four. Good. Harder than the first one, wasn't it.\" " +
                "He finally looks up. \"That was the point of the first one.\"";
            round2.items = new[] { "tension", "escapement", "catch", "face" };
            round2.solution = new[] { "tension", "escapement", "catch", "face" };
            round2.constraints = new[]
            {
                new ArrangementConstraint
                {
                    kind = ConstraintKind.AtPosition,
                    itemA = "tension",
                    slotIndex = 0,
                    playerFacing = "Tension goes in first. Nothing holds without it."
                },
                new ArrangementConstraint
                {
                    kind = ConstraintKind.LeftOf,
                    itemA = "escapement",
                    itemB = "catch",
                    playerFacing = "The escapement seats before the catch, or the catch has " +
                                   "nothing to bite on."
                },
                // Without this the escapement and the catch can swap places with
                // the face and two orders satisfy everything. The face is the
                // last thing on any mechanism anyway - you cannot fit a dial
                // through its own face - so the rule is also true.
                new ArrangementConstraint
                {
                    kind = ConstraintKind.AtEnd,
                    itemA = "face",
                    playerFacing = "The face goes on at an end of the run. You can't reach " +
                                   "past it once it's on."
                }
            };
            round2.grantsClueIds = new[] { "the_setting" };
            AssetDatabase.CreateAsset(round2, $"{Folder}/Puzzle_Arrangement_case05_r2.asset");

            // ---------- round 3: needs both ----------
            var round3 = ScriptableObject.CreateInstance<DeductionPuzzle>();
            round3.question =
                "\"Last thing.\" Dial sets the box down between you. \"Four of mine were in " +
                "this room this week. One of them set that box. Which one?\"";
            round3.solvedLine =
                "\"Nim.\" Dial nods slowly, the way a gauge settles. \"You couldn't have said " +
                "that twenty minutes ago. You didn't know which box, and you didn't know where " +
                "the dial sat.\" He taps the bench twice. \"That's all difficulty is. Not " +
                "making it hard. Making the next thing need the last thing.\"";
            round3.suspects = new[] { nim, baskett, quillon, tare };
            round3.correctSuspectId = "nim";
            round3.wrongAnswerResponses = new[]
            {
                new WrongAnswerResponse
                {
                    suspectId = "baskett",
                    response = "\"Baskett.\" Dial almost smiles. \"The log has him on the " +
                               "welded box, and those are brass shavings under the stool. He'd " +
                               "tell you himself - brass blunts him.\""
                },
                new WrongAnswerResponse
                {
                    suspectId = "quillon",
                    response = "\"Quillon's never held a fine pick, and the fine pick is the " +
                               "one thing missing off that rack.\" He turns the log round. " +
                               "\"Also he was away. It's in the margin. He'd have mentioned it.\""
                },
                new WrongAnswerResponse
                {
                    suspectId = "tare",
                    response = "\"Tare?\" The gauge stops. \"Tare doesn't put dials on boxes, " +
                               "and when she meets one she sets it to seven. You know both of " +
                               "those now. You didn't an hour ago.\""
                }
            };
            AssetDatabase.CreateAsset(round3, $"{Folder}/Puzzle_Deduction_case05_r3.asset");

            // ---------- the case ----------
            var def = ScriptableObject.CreateInstance<CaseDefinition>();
            def.caseId = "case05";
            def.title = "The Difficulty Curve";
            def.teaches = "Difficulty is a shape, not a setting: each step should need the last.";
            def.clues = new[]
            {
                emptyTray, weldedBox, logbook, shavings, toolRack, benchNote,
                theBox, theSetting
            };
            def.rounds = new PuzzleDefinition[] { round1, round2, round3 };
            def.hintLadder = new[]
            {
                "Four of the things you found in here point at people. Two of them name the " +
                "same man, and two name another. That only leaves two standing.",
                "Of the two left, one of them you can only rule out with what the first two " +
                "rounds proved: which box it was, and where the dial came to rest.",
                "Tare doesn't build boxes with dials, and sets any she meets to seven. This box " +
                "has a dial and it rests at four."
            };
            def.secondsBeforeHintOffered = 150f;

            AssetDatabase.CreateAsset(def, $"{Folder}/Case05_TheCurve.asset");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"Case 5 authored to {Folder} as three rounds. " +
                      "Now run Perfect Puzzle > Validate All Cases.", def);
            Selection.activeObject = def;
        }

        private static Suspect MakeSuspect(string id, string displayName, string facts)
        {
            var s = ScriptableObject.CreateInstance<Suspect>();
            s.suspectId = id;
            s.displayName = displayName;
            s.facts = facts;
            AssetDatabase.CreateAsset(s, $"{Folder}/Suspect_{id}.asset");
            return s;
        }

        /// <summary>
        /// Every field is set BEFORE CreateAsset, which is the whole point.
        ///
        /// awardedOnSolve used to be assigned to the returned Clue afterwards,
        /// with EditorUtility.SetDirty to have it written at the next
        /// SaveAssets. That worked twice and then silently did not: the third
        /// author run wrote `awardedOnSolve: 0` to both files, the validator
        /// correctly reported that the awarded clues were not marked, and
        /// nothing about the script had changed. Mutating an object after it has
        /// been serialised and trusting a later save is a race, and a race that
        /// usually wins is worse than one that always loses.
        /// </summary>
        private static Clue MakeClue(string id, string title, string description,
                                     ClueKind kind, string foundWhere, string[] eliminates,
                                     bool awarded = false)
        {
            var c = ScriptableObject.CreateInstance<Clue>();
            c.clueId = id;
            c.title = title;
            c.description = description;
            c.kind = kind;
            c.foundWhere = foundWhere;
            c.eliminates = eliminates;
            c.required = true;
            c.awardedOnSolve = awarded;
            AssetDatabase.CreateAsset(c, $"{Folder}/Clue_{id}.asset");
            return c;
        }
    }
}
