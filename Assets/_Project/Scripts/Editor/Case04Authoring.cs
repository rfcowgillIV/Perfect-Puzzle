using System.IO;
using PerfectPuzzle.Cases;
using UnityEditor;
using UnityEngine;

namespace PerfectPuzzle.EditorTools
{
    /// <summary>
    /// Creates Case 4 "Red Herrings" - Madame Misdirection's case.
    ///
    /// Teaches: misdirection is fun when it is fair. The case contains one clue
    /// that lies, and one clue that proves it lies, and the player has to notice
    /// that the evidence cannot all be true at once.
    ///
    /// The shape of this case is forced by two rules that pull against each other:
    ///
    ///   - Every wrong suspect must be ruled out by at least two clues, so a player
    ///     who misses one can still finish.
    ///   - A red herring must actually mislead.
    ///
    /// Those two together make a clean false accusation impossible: there is no
    /// room for a wrong suspect to look innocent enough to accuse, because every
    /// wrong suspect is already doubly condemned. So the herring does something
    /// better than framing someone - believing it eliminates EVERYONE, including
    /// the real culprit. The player runs out of suspects, which is a much clearer
    /// signal that a held belief is wrong than quietly accusing the wrong person
    /// would be. Then they go looking for which clue to distrust.
    ///
    /// The validator enforces exactly that: solvable with the herring discounted,
    /// and no survivors with it believed.
    ///
    /// Perfect Puzzle > Author Case 4 (Red Herrings)
    /// </summary>
    public static class Case04Authoring
    {
        private const string Folder = "Assets/_Project/Data/Cases/Case04";

        [MenuItem("Perfect Puzzle/Author Case 4 (Red Herrings)")]
        public static void Author()
        {
            Directory.CreateDirectory(Folder);

            // --- suspects ------------------------------------------------
            Suspect understudy = MakeSuspect("understudy", "The Understudy",
                "Size 5 shoes, white silk gloves. Was on stage all evening, singing.");
            Suspect usher = MakeSuspect("usher", "The Usher",
                "Size 11 shoes, no gloves. Worked the foyer, never went backstage.");
            Suspect assistant = MakeSuspect("assistant", "The Assistant",
                "Size 5 shoes, white silk gloves. Backstage the whole evening.");

            // --- honest clues --------------------------------------------
            Clue latch = MakeClue("back_latch", "The latch at the back",
                "The case was opened from behind. You can only reach that latch from backstage.",
                ClueKind.Physical, "Behind the display case",
                new[] { "understudy", "usher" }, null);

            Clue fibre = MakeClue("glove_fibre", "White silk fibre",
                "A thread of white silk caught on the latch. Gloves, and good ones.",
                ClueKind.Physical, "Snagged on the latch",
                new[] { "usher" }, null);

            Clue scuffs = MakeClue("scuffs", "Small scuffs in the dust",
                "Backstage, in the dust behind the case. Size five, give or take.",
                ClueKind.Physical, "The floor behind the case",
                new[] { "usher" }, null);

            Clue overture = MakeClue("overture", "The overture",
                "\"Whoever it was, they were humming the overture.\" The Understudy was " +
                "singing it on stage at that exact moment, in front of four hundred people.",
                ClueKind.Testimony, "Talk to Madame Misdirection",
                new[] { "understudy" }, null);

            // --- the lie, and the thing that exposes it -------------------
            // Believing the stub removes the Assistant - the real culprit - from
            // the board, which is what makes it a herring rather than scenery.
            Clue stub = MakeClue("ticket_stub", "A torn ticket stub",
                "A foyer ticket stub, lying inside the open case. Nobody backstage " +
                "would be carrying one of these.",
                ClueKind.Physical, "Inside the case",
                new[] { "understudy", "assistant" }, "madame_pocket");

            Clue pocket = MakeClue("madame_pocket", "Madame's pocket",
                "\"That stub? I tore it myself before the doors opened, darling, and it " +
                "sat in my pocket until the interval. It was never dropped. Somebody put " +
                "it there for you to find.\"",
                ClueKind.Testimony, "Talk to Madame Misdirection",
                new string[0], null);

            // --- the puzzle ----------------------------------------------
            var puzzle = ScriptableObject.CreateInstance<DeductionPuzzle>();
            puzzle.question =
                "Madame Misdirection fans herself and watches you. \"Somebody opened my case " +
                "and swapped the pieces. Everything you need is here - though not everything " +
                "here is true. Who was it?\"";
            puzzle.solvedLine =
                "Madame Misdirection claps once, delighted. \"You doubted the right thing. " +
                "Anybody can follow evidence, darling. The trick is knowing which piece of it " +
                "is lying to you.\"";
            puzzle.suspects = new[] { understudy, usher, assistant };
            puzzle.correctSuspectId = "assistant";
            puzzle.wrongAnswerResponses = new[]
            {
                new WrongAnswerResponse
                {
                    suspectId = "understudy",
                    response = "The Understudy was on stage singing the overture when it happened, " +
                               "in front of four hundred witnesses."
                },
                new WrongAnswerResponse
                {
                    suspectId = "usher",
                    response = "The case was opened from the back, which you can only reach " +
                               "backstage. The Usher never left the foyer."
                }
            };
            AssetDatabase.CreateAsset(puzzle, $"{Folder}/Puzzle_Deduction_case04.asset");

            // --- the case ------------------------------------------------
            var def = ScriptableObject.CreateInstance<CaseDefinition>();
            def.caseId = "case04";
            def.title = "Red Herrings";
            def.teaches = "Misdirection is fair when the player can see through it.";
            def.clues = new[] { latch, fibre, scuffs, overture, stub, pocket };
            def.puzzle = puzzle;
            def.hintLadder = new[]
            {
                "Count your suspects. If every one of them is ruled out, one of your clues is wrong.",
                "Five clues describe the person. One describes the room. Which one could have been put there on purpose?",
                "Madame tore that ticket stub herself, before the doors opened. It was planted. " +
                "Ignore it, and only one person is left: gloves, size five, and backstage all evening."
            };
            def.secondsBeforeHintOffered = 150f;

            AssetDatabase.CreateAsset(def, $"{Folder}/Case04_RedHerrings.asset");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"Case 4 authored to {Folder}. Run Perfect Puzzle > Validate All Cases.");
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

        private static Clue MakeClue(string id, string title, string description, ClueKind kind,
                                     string foundWhere, string[] eliminates, string discreditedBy)
        {
            var c = ScriptableObject.CreateInstance<Clue>();
            c.clueId = id;
            c.title = title;
            c.description = description;
            c.kind = kind;
            c.foundWhere = foundWhere;
            c.eliminates = eliminates ?? new string[0];
            c.required = true;
            c.discreditedBy = discreditedBy;
            AssetDatabase.CreateAsset(c, $"{Folder}/Clue_{id}.asset");
            return c;
        }
    }
}
