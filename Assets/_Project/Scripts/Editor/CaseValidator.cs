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

                List<string> problems = Validate(def);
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

            IReadOnlyList<PuzzleDefinition> rounds = def.Rounds;
            if (rounds.Count == 0)
            {
                problems.Add("No puzzle assigned, in either 'puzzle' or 'rounds'.");
                return problems;
            }

            for (int i = 0; i < rounds.Count; i++)
            {
                if (rounds[i] == null)
                {
                    problems.Add($"Round {i + 1} is empty.");
                    continue;
                }

                problems.AddRange(rounds.Count == 1
                    ? rounds[i].Validate(def)
                    : rounds[i].Validate(def).Select(p => $"Round {i + 1}: {p}"));
            }

            ValidateRounds(def, rounds, problems);

            return problems;
        }

        /// <summary>
        /// The rules that only apply to a case played in several rounds.
        ///
        /// The one that matters is the last: the final round must be unsolvable
        /// without what the earlier rounds hand over. A case can otherwise be
        /// three puzzles in a row that happen to share a room, and the ramp the
        /// player is supposed to FEEL is decorative - which is precisely the
        /// failure Case 5 exists to avoid. It is the same shape of check as the
        /// red-herring rule in DeductionPuzzle: not "is this well formed" but
        /// "does this actually do the thing it claims to".
        ///
        /// It is checked by taking the awarded clues away and asking the last
        /// round to validate itself. A round that still reports a single sound
        /// answer never needed them.
        /// </summary>
        private static void ValidateRounds(CaseDefinition def,
                                           IReadOnlyList<PuzzleDefinition> rounds,
                                           List<string> problems)
        {
            Clue[] clues = def.clues?.Where(c => c != null).ToArray() ?? System.Array.Empty<Clue>();

            var grantedBy = new Dictionary<string, int>();
            for (int i = 0; i < rounds.Count; i++)
            {
                if (rounds[i]?.grantsClueIds == null) continue;

                foreach (string id in rounds[i].grantsClueIds.Where(x => !string.IsNullOrWhiteSpace(x)))
                {
                    Clue clue = clues.FirstOrDefault(c => c.clueId == id);
                    if (clue == null)
                    {
                        problems.Add($"Round {i + 1} grants clue '{id}', which is not a clue " +
                                     "in this case.");
                        continue;
                    }

                    if (!clue.awardedOnSolve)
                        problems.Add($"Round {i + 1} grants clue '{id}', but it is not marked " +
                                     "awardedOnSolve - so it is also lying in the room and the " +
                                     "player can have it before earning it.");

                    if (grantedBy.TryGetValue(id, out int first))
                        problems.Add($"Clue '{id}' is granted by both round {first + 1} and " +
                                     $"round {i + 1}.");
                    else
                        grantedBy[id] = i;

                    if (i == rounds.Count - 1)
                        problems.Add($"The last round grants clue '{id}'. Nothing comes after " +
                                     "it, so the clue can never be used.");
                }
            }

            foreach (Clue orphan in clues.Where(c => c.awardedOnSolve && !grantedBy.ContainsKey(c.clueId)))
                problems.Add($"Clue '{orphan.clueId}' is marked awardedOnSolve but no round " +
                             "grants it, so the player can never obtain it.");

            if (rounds.Count < 2 || grantedBy.Count == 0) return;

            // Take the awarded clues away and ask the last round to check itself.
            PuzzleDefinition last = rounds[rounds.Count - 1];
            if (last == null) return;

            var stripped = ScriptableObject.CreateInstance<CaseDefinition>();
            try
            {
                stripped.caseId = def.caseId;
                stripped.title = def.title;
                stripped.teaches = def.teaches;
                stripped.hintLadder = def.hintLadder;
                stripped.clues = clues.Where(c => !c.awardedOnSolve).ToArray();

                // The rounds come across too. Without them the stripped case has
                // no vocabulary, so a clue naming another round's answer id reads
                // as a typo - and the round would then "fail" for a reason
                // created by the stripping, which would pass this rule for
                // exactly the wrong reason.
                stripped.rounds = def.rounds;

                // And the pass condition is specific rather than "reported
                // something". The question is whether taking the awarded clues
                // away leaves the round without a single answer - not whether it
                // leaves it imperfect in some other way.
                bool broke = last.Validate(stripped).Any(
                    p => p.StartsWith("Ambiguous") || p.StartsWith("Unsolvable"));

                if (!broke)
                    problems.Add(
                        $"The last round still has exactly one answer without the " +
                        $"{grantedBy.Count} clue(s) the earlier rounds hand over, so the rounds " +
                        "do not build on each other. Either make the final round depend on what " +
                        "was just proved, or this is several puzzles sharing a room rather than " +
                        "a curve.");
            }
            finally
            {
                Object.DestroyImmediate(stripped);
            }
        }
    }
}
