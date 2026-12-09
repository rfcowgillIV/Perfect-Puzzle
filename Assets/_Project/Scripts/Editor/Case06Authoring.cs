using System.IO;
using PerfectPuzzle.Cases;
using UnityEditor;
using UnityEngine;

namespace PerfectPuzzle.EditorTools
{
    /// <summary>
    /// Creates Case 6 "The Aha!" - Professor Aha's lecture room.
    ///
    /// Unlike every other case, this asset is not a puzzle. It is an INGREDIENT
    /// BOX: six suspects, seven clues and a proof, from which the PLAYER
    /// assembles a case at runtime while Aha judges it with the real validator.
    /// So there is no correctSuspectId here and no chosen clue set - those are
    /// the player's five decisions, and the whole case is about making them.
    ///
    /// THE SHAPE OF THE CLUE TRAY, which is the actual design work:
    ///
    /// Six of the seven clues rule out exactly TWO of the four main suspects,
    /// and they are the six distinct pairs. That has a property worth having:
    /// for any suspect you want to be guilty, exactly three clues fail to
    /// accuse them, and those three cover the other three suspects twice each.
    /// So every culprit has exactly one correct clue set, and the insight the
    /// player needs is "choose the three clues that do NOT accuse my person".
    /// Before they see it, Aha keeps telling them they have ruled out
    /// everybody. After they see it, it is easy. That is an aha, in a case
    /// called The Aha.
    ///
    /// The seventh clue, the limp, rules out only one person. It is weak on
    /// purpose. Without it every single-survivor set covers the others exactly
    /// twice, so the Case 3 lesson - a wrong answer needs ruling out TWICE, or
    /// missing one clue strands the player - could never fire. The limp makes
    /// nine of the thirty-five sets land exactly there.
    ///
    /// The enumeration of the whole space, verified by Case06Reachability:
    ///
    ///     cast 3   5 valid   4 thin   26 unsolvable
    ///     cast 4   4 valid   9 thin   22 unsolvable
    ///     cast 6                      35 ambiguous
    ///
    /// Cast six is the trap the design always wanted: no clue speaks to the
    /// verger or the student, so adding them cannot be rescued by any choice
    /// of clues. Adding suspects without adding evidence makes a puzzle
    /// unsolvable, and the player gets to discover that by doing it.
    ///
    /// Perfect Puzzle > Author Case 6 (The Aha)
    /// </summary>
    public static class Case06Authoring
    {
        private const string Folder = "Assets/_Project/Data/Cases/Case06";

        /// <summary>The cast, in the order the player's size choice adds them.</summary>
        public static readonly string[] CastOrder =
            { "porter", "bursar", "fellow", "cook", "verger", "student" };

        /// <summary>The ids of the seven tray clues, in tray order.</summary>
        public static readonly string[] TrayClues =
            { "before_six", "top_shelf", "keys", "ink", "flour", "second_box", "limp" };

        /// <summary>The clue that discredits whichever clue the player calls a herring.</summary>
        public const string ProofClueId = "second_box_still_full";

        [MenuItem("Perfect Puzzle/Author Case 6 (The Aha)")]
        public static void Author()
        {
            Directory.CreateDirectory(Folder);

            Suspect[] cast =
            {
                MakeSuspect("porter", "The Porter",
                    "Keys to everything and up before anyone. Has opinions about who belongs " +
                    "in which building and shares them freely."),
                MakeSuspect("bursar", "The Bursar",
                    "Counts everything twice and writes it down both times. Short, and sensitive " +
                    "about it."),
                MakeSuspect("fellow", "The Visiting Fellow",
                    "Here a week, knows nobody, and has not stopped writing since he arrived. " +
                    "Walks with a slight favour to the left."),
                MakeSuspect("cook", "The Cook",
                    "Flour on everything she touches, including, today, the chalk tray. Knows " +
                    "every cupboard in the building and what is at the back of it."),
                MakeSuspect("verger", "The Verger",
                    "Dusts the hall at dawn and is never seen otherwise. Nothing in this room " +
                    "has anything to say about him, which is rather the point."),
                MakeSuspect("student", "The Student",
                    "Permanently in the library and permanently behind. Nothing here speaks to " +
                    "her either."),
            };

            // Six pairs, one clue each. Every clue has a reason, because a
            // constraint the player cannot believe is a constraint they will
            // argue with instead of using.
            MakeClue("before_six", "Before six",
                "The chalk was gone before six. Only the Porter and the Cook have any business " +
                "in the building that early.",
                ClueKind.Observation, new[] { "bursar", "fellow" });

            MakeClue("top_shelf", "The top shelf",
                "It came off the top shelf, and the stool has not been moved. You would need " +
                "the height - which rules out two people who have complained about that shelf.",
                ClueKind.Physical, new[] { "bursar", "cook" });

            MakeClue("keys", "Locked, not forced",
                "The cupboard was locked afterwards and the lock is unmarked. Only the Porter " +
                "and the Bursar carry a key to it.",
                ClueKind.Physical, new[] { "fellow", "cook" });

            MakeClue("ink", "Ink on the handle",
                "A thumbprint of fresh ink on the cupboard handle. Neither the Porter nor the " +
                "Bursar has touched a pen in years; they both sign with a stamp.",
                ClueKind.Physical, new[] { "porter", "bursar" });

            MakeClue("flour", "Flour on the tray",
                "Flour, unmistakably, across the chalk tray. The Porter and the Fellow were " +
                "nowhere near the kitchens today and can both prove it.",
                ClueKind.Physical, new[] { "porter", "fellow" });

            MakeClue("second_box", "They did not know",
                "Whoever took it did not know there is a second box at the back of the " +
                "cupboard, or they would have taken that instead. The Porter and the Cook both " +
                "know perfectly well.",
                ClueKind.Observation, new[] { "porter", "cook" });

            // The weak one. Named so the player can see it is thinner than the
            // others before they pick it, because a trap you cannot see coming
            // teaches nothing.
            MakeClue("limp", "A favoured leg",
                "Whoever carried it was favouring their left leg - one shallow footprint in the " +
                "chalk dust and one deep. That is one person in this building, and only one.",
                ClueKind.Observation, new[] { "fellow" });

            // The proof. Not part of the tray: it is what the player may plant
            // alongside a clue they have decided to call a lie.
            MakeClue(ProofClueId, "The second box, still full",
                "At the back of the cupboard, exactly where it always is: the second box, " +
                "untouched. Whatever that other clue seemed to prove, it cannot have meant " +
                "what it looked like.",
                ClueKind.Physical, new string[0]);

            // The template puzzle. The player's choices trim and reshape a copy
            // of this at runtime; nothing here is the answer to anything.
            //
            // Every suspect carries a wrong-answer response, authored once, so
            // the validator's "no wrong-answer response for X" rule never fires
            // at the player. They are choosing evidence, not writing dialogue,
            // and a rule they cannot act on is noise in Aha's mouth.
            var template = ScriptableObject.CreateInstance<DeductionPuzzle>();
            template.question = "Who took the chalk?";
            template.suspects = cast;
            template.correctSuspectId = string.Empty;   // the player decides
            template.wrongAnswerResponses = new[]
            {
                Response("porter", "\"Not the Porter,\" says Aha. \"Look at what you planted.\""),
                Response("bursar", "\"The Bursar is already out, by your own evidence.\""),
                Response("fellow", "\"Your own clues clear the Fellow. Read them again.\""),
                Response("cook", "\"The Cook? You ruled her out yourself, twice over.\""),
                Response("verger", "\"The Verger. Yes. Nothing in your puzzle touches him at " +
                                   "all - which is exactly the trouble with him.\""),
                Response("student", "\"The Student is in the same position as the Verger: " +
                                    "entirely unaccounted for.\""),
            };
            AssetDatabase.CreateAsset(template, $"{Folder}/Puzzle_Template_case06.asset");

            var def = ScriptableObject.CreateInstance<CaseDefinition>();
            def.caseId = "case06";
            def.title = "The Aha!";

            // Set BEFORE CreateAsset. Mutating a ScriptableObject after
            // CreateAsset has serialised it is the race that shipped
            // awardedOnSolve: 0 to disk twice in Case 5.
            def.isIngredientBox = true;
            def.teaches = "A puzzle is five decisions, and all five have to hold at once.";
            def.clues = LoadAll();
            def.puzzle = template;
            def.hintLadder = new[]
            {
                "Aha is not being difficult. Read what he says as a list of what is wrong, " +
                "and fix one thing at a time.",
                "If he keeps saying you have ruled out everybody, you are planting clues that " +
                "accuse the person you chose.",
                "Decide who did it first. Then plant only the clues that do not accuse them.",
            };
            def.secondsBeforeHintOffered = 180f;

            AssetDatabase.CreateAsset(def, $"{Folder}/Case06_TheAha.asset");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"Case 6 ingredient box authored to {Folder}: {cast.Length} suspects, " +
                      $"{TrayClues.Length} tray clues and a proof. " +
                      "Now run Perfect Puzzle > Check Case 6 Is Winnable.", def);
            Selection.activeObject = def;
        }

        private static WrongAnswerResponse Response(string id, string text) =>
            new WrongAnswerResponse { suspectId = id, response = text };

        private static Clue[] LoadAll()
        {
            var all = new System.Collections.Generic.List<Clue>();
            foreach (string id in TrayClues) all.Add(Load(id));
            all.Add(Load(ProofClueId));
            return all.ToArray();
        }

        private static Clue Load(string id) =>
            AssetDatabase.LoadAssetAtPath<Clue>($"{Folder}/Clue_{id}.asset");

        private static Suspect MakeSuspect(string id, string displayName, string facts)
        {
            var s = ScriptableObject.CreateInstance<Suspect>();
            s.suspectId = id;
            s.displayName = displayName;
            s.facts = facts;
            AssetDatabase.CreateAsset(s, $"{Folder}/Suspect_{id}.asset");
            return s;
        }

        private static Clue MakeClue(string id, string title, string description,
                                     ClueKind kind, string[] eliminates)
        {
            var c = ScriptableObject.CreateInstance<Clue>();
            c.clueId = id;
            c.title = title;
            c.description = description;
            c.kind = kind;
            c.foundWhere = "On Aha's bench, waiting to be planted";
            c.eliminates = eliminates;
            c.required = true;
            AssetDatabase.CreateAsset(c, $"{Folder}/Clue_{id}.asset");
            return c;
        }
    }
}
