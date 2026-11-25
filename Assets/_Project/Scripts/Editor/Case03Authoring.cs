using System.IO;
using PerfectPuzzle.Cases;
using UnityEditor;
using UnityEngine;

namespace PerfectPuzzle.EditorTools
{
    /// <summary>
    /// Creates Case 3 "The Clues" as real assets, from the spec.
    ///
    /// Authored in code rather than by hand so the case can be regenerated after a
    /// spec change, and so the data is reviewable in a diff rather than buried in
    /// YAML. Once a case is settled it can be tweaked in the Inspector like any
    /// other asset.
    ///
    /// Perfect Puzzle > Author Case 3 (The Clues)
    /// </summary>
    public static class Case03Authoring
    {
        private const string Folder = "Assets/_Project/Data/Cases/Case03";

        [MenuItem("Perfect Puzzle/Author Case 3 (The Clues)")]
        public static void Author()
        {
            Directory.CreateDirectory(Folder);

            // --- suspects ------------------------------------------------
            Suspect cook = MakeSuspect("cook", "The Cook",
                "Size 9 boots. Wears a white apron. Was carrying a tray.");
            Suspect gardener = MakeSuspect("gardener", "The Gardener",
                "Size 7 boots. Wears a blue apron. Works the far beds.");
            Suspect butler = MakeSuspect("butler", "The Butler",
                "Size 7 boots. No apron. Came in through the front door, hands free.");

            // --- clues ---------------------------------------------------
            // Each clue's eliminations are the whole logic of the case. The
            // validator reads these to prove exactly one suspect survives.
            Clue bootprint = MakeClue("bootprint", "Muddy bootprint",
                "A small print by the door, roughly a size 7.",
                ClueKind.Physical, "By the potting shed door",
                new[] { "cook" });

            Clue soil = MakeClue("soil", "Garden soil on the sill",
                "Fresh soil on the window ledge, from the far beds.",
                ClueKind.Physical, "The window ledge",
                new[] { "cook", "butler" });

            Clue apron = MakeClue("apron_string", "Torn apron string",
                "A length of blue cotton caught on the bench.",
                ClueKind.Physical, "Snagged on the workbench",
                new[] { "cook", "butler" });

            Clue viaWindow = MakeClue("testimony_window", "Clue's testimony",
                "\"They came in through the window, they did.\"",
                ClueKind.Testimony, "Talk to Clue",
                new[] { "butler" });

            Clue handsFull = MakeClue("testimony_hands", "Clue-ette's testimony",
                "\"Whoever it was, they were carrying something in both hands.\"",
                ClueKind.Testimony, "Talk to Clue-ette",
                new[] { "butler" });

            // --- the puzzle ----------------------------------------------
            var puzzle = ScriptableObject.CreateInstance<DeductionPuzzle>();
            puzzle.question =
                "Clue-ette snaps her notebook shut. \"Three of them were about that morning, " +
                "and your notebook rules out all but one. Who went through the window?\"";
            puzzle.solvedLine =
                "Clue and Clue-ette look at each other, then back at you. \"Every clue pointed " +
                "the same way. You just had to follow them.\"";
            puzzle.suspects = new[] { cook, gardener, butler };
            puzzle.correctSuspectId = "gardener";
            puzzle.wrongAnswerResponses = new[]
            {
                new WrongAnswerResponse
                {
                    suspectId = "cook",
                    response = "The print by the door is a size 7. The Cook's boots are size 9."
                },
                new WrongAnswerResponse
                {
                    suspectId = "butler",
                    response = "Clue saw them come in through the window. The Butler used the front door."
                }
            };
            AssetDatabase.CreateAsset(puzzle, $"{Folder}/Puzzle_Deduction_case03.asset");

            // --- the case ------------------------------------------------
            var def = ScriptableObject.CreateInstance<CaseDefinition>();
            def.caseId = "case03";
            def.title = "The Clues";
            def.teaches = "Clues must connect, and be discoverable.";
            def.clues = new[] { bootprint, soil, apron, viaWindow, handsFull };
            def.puzzle = puzzle;

            def.hintLadder = new[]
            {
                "Two of your clues describe the person's body - their feet and their clothes. Start with those.",
                "The bootprint rules out one suspect. The apron string rules out two.",
                "Size 7 boots, a blue apron, and soil from the far beds all describe the same person."
            };

            def.secondsBeforeHintOffered = 120f;

            AssetDatabase.CreateAsset(def, $"{Folder}/Case03_TheClues.asset");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"Case 3 authored to {Folder}. Now run Perfect Puzzle > Validate All Cases.");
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

        private static Clue MakeClue(string id, string title, string description,
                                     ClueKind kind, string foundWhere, string[] eliminates)
        {
            var c = ScriptableObject.CreateInstance<Clue>();
            c.clueId = id;
            c.title = title;
            c.description = description;
            c.kind = kind;
            c.foundWhere = foundWhere;
            c.eliminates = eliminates;
            c.required = true;
            AssetDatabase.CreateAsset(c, $"{Folder}/Clue_{id}.asset");
            return c;
        }
    }
}
