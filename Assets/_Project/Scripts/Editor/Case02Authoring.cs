using System.IO;
using PerfectPuzzle.Cases;
using UnityEditor;
using UnityEngine;

namespace PerfectPuzzle.EditorTools
{
    /// <summary>
    /// Creates Case 2 "The Rules" - Captain Constraint's tile puzzle.
    ///
    /// This case is also the regression test for the ambiguity bug, and it has now
    /// caught that bug twice.
    ///
    /// Round 1 - the original rules were:
    ///     green at an end, red not next to blue
    /// A spec review caught that the mirror image satisfies them too.
    ///
    /// Round 2 - the hand-written fix added "yellow left of blue" to kill the
    /// mirror. The validator ran it and found the rules STILL allowed two
    /// arrangements: green-red-yellow-blue and red-yellow-blue-green. Killing the
    /// mirror was not enough, because green could still sit at the other end with a
    /// different order behind it. A careful human missed this; the exhaustive check
    /// found it in milliseconds.
    ///
    /// The real fix is to pin green to the LEFT end rather than either end. That
    /// leaves exactly one arrangement.
    ///
    /// To watch it fail again, change the first constraint back to AtEnd and re-run
    /// Perfect Puzzle > Validate All Cases.
    ///
    /// Perfect Puzzle > Author Case 2 (The Rules)
    /// </summary>
    public static class Case02Authoring
    {
        private const string Folder = "Assets/_Project/Data/Cases/Case02";

        [MenuItem("Perfect Puzzle/Author Case 2 (The Rules)")]
        public static void Author()
        {
            Directory.CreateDirectory(Folder);

            Clue rule1 = MakeClue("rule_count", "Rule card 1",
                "\"Four tiles. Each goes in one slot.\"", "Pinned to the board");
            Clue rule2 = MakeClue("rule_red_blue", "Rule card 2",
                "\"The red tile may not touch the blue tile.\"", "In the Captain's hand");
            Clue rule3 = MakeClue("rule_green_end", "Rule card 3",
                "\"The green tile must sit at the left end.\"", "On the floor, under the bench");
            Clue rule4 = MakeClue("rule_yellow", "Rule card 4",
                "\"Ah. I should have mentioned - yellow sits left of blue.\"",
                "Produced after your first wrong attempt");

            var puzzle = ScriptableObject.CreateInstance<ArrangementPuzzle>();
            puzzle.question =
                "Captain Constraint plants a boot on the bench. \"Four tiles, four slots, " +
                "and rules about both. Lay them out properly and I'll let you past.\"";
            puzzle.solvedLine =
                "The Captain inspects the row, then salutes. \"Every rule obeyed and only one " +
                "way to do it. THAT is a puzzle.\"";
            puzzle.items = new[] { "green", "red", "yellow", "blue" };
            puzzle.solution = new[] { "green", "red", "yellow", "blue" };
            puzzle.constraints = new[]
            {
                new ArrangementConstraint
                {
                    kind = ConstraintKind.AtPosition,
                    itemA = "green",
                    slotIndex = 0,
                    playerFacing = "The green tile must sit at the left end."
                },
                new ArrangementConstraint
                {
                    kind = ConstraintKind.NotAdjacent,
                    itemA = "red",
                    itemB = "blue",
                    playerFacing = "The red tile may not touch the blue tile."
                },
                // The mirror-killer. Without this, green-red-yellow-blue and
                // blue-yellow-red-green are both valid.
                new ArrangementConstraint
                {
                    kind = ConstraintKind.LeftOf,
                    itemA = "yellow",
                    itemB = "blue",
                    playerFacing = "The yellow tile sits to the left of the blue tile."
                }
            };
            AssetDatabase.CreateAsset(puzzle, $"{Folder}/Puzzle_Arrangement_case02.asset");

            var def = ScriptableObject.CreateInstance<CaseDefinition>();
            def.caseId = "case02";
            def.title = "The Rules";
            def.teaches = "Constraints are what make a puzzle interesting.";
            def.clues = new[] { rule1, rule2, rule3, rule4 };
            def.puzzle = puzzle;
            def.hintLadder = new[]
            {
                "The Captain said green has to sit at the left end. Start there.",
                "Green is on the left. Red and blue can't touch, so something has to sit between them.",
                "Green first, then red. Yellow separates red from blue, so blue goes last."
            };
            def.secondsBeforeHintOffered = 120f;

            AssetDatabase.CreateAsset(def, $"{Folder}/Case02_TheRules.asset");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"Case 2 authored to {Folder}. Run Perfect Puzzle > Validate All Cases.");
            Selection.activeObject = def;
        }

        private static Clue MakeClue(string id, string title, string description, string foundWhere)
        {
            var c = ScriptableObject.CreateInstance<Clue>();
            c.clueId = id;
            c.title = title;
            c.description = description;
            c.kind = ClueKind.Document;
            c.foundWhere = foundWhere;
            c.eliminates = new string[0];
            c.required = true;
            AssetDatabase.CreateAsset(c, $"{Folder}/Clue_{id}.asset");
            return c;
        }
    }
}
