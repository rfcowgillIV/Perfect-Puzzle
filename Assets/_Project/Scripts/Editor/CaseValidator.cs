using System.Collections.Generic;
using System.Linq;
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

                // Case 6's tray of parts. Validating it is meaningless - it
                // has no answer because the player supplies one - so say what
                // it is and where the real check lives.
                if (def.isIngredientBox)
                {
                    Debug.Log($"PARTS {def.title}  (not a case - run Perfect Puzzle > " +
                              $"Check Case 6 Is Winnable)  ({path})", def);
                    continue;
                }

                List<string> problems = def.Validate();
                if (problems.Count == 0)
                {
                    string kind = def.Rounds.Count == 0
                        ? "none"
                        : string.Join(" -> ", def.Rounds.Select(r => r == null ? "?" : r.PuzzleKind));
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

            Debug.Log($"Case validator: {guids.Length - failed} passed or skipped, " +
                      $"{failed} failed.");
        }

    }
}
