using System.Collections.Generic;
using System.Text;
using PerfectPuzzle.Cases;
using UnityEditor;
using UnityEngine;

namespace PerfectPuzzle.EditorTools
{
    /// <summary>
    /// Checks every case against the project's fairness rules.
    ///
    /// The rules exist because breaking them is what turns deduction from rewarding
    /// into frustrating:
    ///   1. Exactly one solution. No second valid reading.
    ///   2. Wrong answers are ruled out by more than one clue, so missing a clue
    ///      does not make the case unsolvable.
    ///   3. Three hint steps, all filled in.
    ///   4. A wrong answer always explains which clue contradicts it.
    ///   5. Ids are present and unique.
    ///
    /// Rules 1, 2 and 4 are puzzle-specific and live on each PuzzleDefinition;
    /// this class owns the rest and collects the results.
    ///
    /// Perfect Puzzle > Validate All Cases
    /// </summary>
    public static class CaseValidator
    {
        [MenuItem("Perfect Puzzle/Validate All Cases")]
        public static void ValidateAll()
        {
            string[] guids = AssetDatabase.FindAssets("t:CaseDefinition");
            if (guids.Length == 0)
            {
                Debug.LogWarning("Case validator: no CaseDefinition assets found.");
                return;
            }

            int failed = 0;
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var def = AssetDatabase.LoadAssetAtPath<CaseDefinition>(path);
                if (def == null) continue;

                List<string> problems = Validate(def);
                if (problems.Count == 0)
                {
                    string kind = def.puzzle != null ? def.puzzle.PuzzleKind : "none";
                    Debug.Log($"PASS  {def.title}  [{kind}]  ({path})", def);
                }
                else
                {
                    failed++;
                    var sb = new StringBuilder();
                    sb.AppendLine($"FAIL  {def.title}  ({path})");
                    foreach (string p in problems) sb.AppendLine("  - " + p);
                    Debug.LogError(sb.ToString(), def);
                }
            }

            Debug.Log($"Case validator: {guids.Length - failed} passed, {failed} failed.");
        }

        /// <summary>Returns a list of problems. Empty means the case is sound.</summary>
        public static List<string> Validate(CaseDefinition def)
        {
            var problems = new List<string>();

            if (string.IsNullOrWhiteSpace(def.teaches))
                problems.Add("'teaches' is empty. Every case must teach exactly one concept.");

            if (def.clues == null || def.clues.Length == 0)
            {
                problems.Add("Has no clues.");
            }
            else
            {
                var clueIds = new List<string>();
                foreach (Clue c in def.clues)
                {
                    if (c == null) { problems.Add("A clue slot is empty."); continue; }
                    if (string.IsNullOrWhiteSpace(c.clueId))
                        problems.Add($"Clue '{c.name}' has no clueId.");
                    else if (clueIds.Contains(c.clueId))
                        problems.Add($"Duplicate clueId '{c.clueId}'.");
                    else
                        clueIds.Add(c.clueId);
                }
            }

            if (def.hintLadder == null || def.hintLadder.Length != 3)
            {
                problems.Add("Hint ladder must have exactly 3 steps.");
            }
            else
            {
                for (int i = 0; i < 3; i++)
                    if (string.IsNullOrWhiteSpace(def.hintLadder[i]))
                        problems.Add($"Hint step {i + 1} is empty.");
            }

            if (def.puzzle == null)
                problems.Add("No puzzle assigned.");
            else
                problems.AddRange(def.puzzle.Validate(def));

            return problems;
        }
    }
}
