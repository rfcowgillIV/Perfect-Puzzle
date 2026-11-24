using System.IO;
using PerfectPuzzle.Cases;
using UnityEditor;
using UnityEngine;

namespace PerfectPuzzle.EditorTools
{
    /// <summary>
    /// Creates Case 1 "The Goal" - the opening case, where Gola Goalsworth refuses
    /// to help until the detective can say what they are actually trying to do.
    ///
    /// This is the tutorial, so the puzzle is a single question with three options.
    /// The fairness contract is the same as every other case: each wrong option
    /// must be ruled out by a clue the player has already read, not by taste.
    ///   - "Find the missing lid" dies to the partner's note (lids are cheating)
    ///   - "Buy a new jigsaw" dies to the birthday card (THIS jigsaw is the gift)
    /// which leaves exactly one answer.
    ///
    /// Perfect Puzzle > Author Case 1 (The Goal)
    /// </summary>
    public static class Case01Authoring
    {
        private const string Folder = "Assets/_Project/Data/Cases/Case01";

        [MenuItem("Perfect Puzzle/Author Case 1 (The Goal)")]
        private static void AuthorMenu() => Author();

        public static CaseDefinition Author()
        {
            Directory.CreateDirectory(Folder);

            Clue card = MakeClue("birthday_card", "Birthday card",
                "\"To my favourite puzzler. Love always.\" The envelope is addressed to your partner, and this jigsaw is what goes inside it.",
                ClueKind.Document, "On the desk",
                new[] { "buy_new" });

            Clue box = MakeClue("lidless_box", "Jigsaw box with no lid",
                "Five hundred pieces and no picture to work from. The lid is nowhere in the room.",
                ClueKind.Physical, "Under the table",
                new string[0]);

            Clue note = MakeClue("partner_note", "Your partner's note",
                "\"I never look at the lid. That's cheating.\"",
                ClueKind.Document, "Pinned to the corkboard",
                new[] { "find_lid" });

            var puzzle = ScriptableObject.CreateInstance<MultipleChoicePuzzle>();
            puzzle.question = "Gola plants himself in front of the table. \"Before you touch a single piece - what are we actually trying to do?\"";
            puzzle.solvedLine = "Gola straightens up, delighted. \"THAT is the goal. Now we can start.\"";
            puzzle.correctOptionId = "finish_without_lid";
            puzzle.options = new[]
            {
                new ChoiceOption
                {
                    optionId = "find_lid",
                    text = "Find the missing lid.",
                    rebuttal = "Gola taps the corkboard. \"Their note says looking at the lid is cheating. Finding it would spoil the gift.\""
                },
                new ChoiceOption
                {
                    optionId = "finish_without_lid",
                    text = "Finish the jigsaw without the lid.",
                    rebuttal = ""
                },
                new ChoiceOption
                {
                    optionId = "buy_new",
                    text = "Buy a different jigsaw.",
                    rebuttal = "Gola points at the card. \"That card is addressed to this gift. A different jigsaw isn't the one they asked for.\""
                }
            };
            AssetDatabase.CreateAsset(puzzle, $"{Folder}/Puzzle_Choice_case01.asset");

            var def = ScriptableObject.CreateInstance<CaseDefinition>();
            def.caseId = "case01";
            def.title = "The Goal";
            def.teaches = "Every puzzle needs a clear goal.";
            def.clues = new[] { card, box, note };
            def.puzzle = puzzle;
            def.hintLadder = new[]
            {
                "Gola keeps pointing at the corkboard. What did your partner say about lids?",
                "The note rules out one of these answers. The card rules out another.",
                "Your partner thinks using the lid is cheating, and the card says this jigsaw is the gift. That leaves one answer."
            };
            // The opening case: offer help sooner than the 120s used later on.
            def.secondsBeforeHintOffered = 75f;

            AssetDatabase.CreateAsset(def, $"{Folder}/Case01_TheGoal.asset");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"Case 1 authored to {Folder}. Run Perfect Puzzle > Validate All Cases.");
            Selection.activeObject = def;
            return def;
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
