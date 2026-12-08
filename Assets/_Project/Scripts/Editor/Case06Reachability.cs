using System.Collections.Generic;
using System.Linq;
using PerfectPuzzle.Cases;
using PerfectPuzzle.Runtime;
using UnityEditor;
using UnityEngine;

namespace PerfectPuzzle.EditorTools
{
    /// <summary>
    /// Checks that Case 6 can be won - and, just as important, that every one
    /// of its five traps can be fallen into.
    ///
    /// This is the Case 6 equivalent of the fairness validator, pointed at the
    /// game rather than at a case. In every other case Claude authors a puzzle
    /// and a rule checks it. Here the PLAYER authors the puzzle, so the thing
    /// worth checking is the space they are authoring in:
    ///
    ///   - at least one combination validates clean, or the case is unwinnable
    ///   - each lesson's failure is reachable, or that lesson cannot be taught
    ///
    /// The second half is the one that would otherwise rot silently. A trap
    /// nobody can trigger is a lesson nobody can learn, and nothing else in
    /// the project would ever notice: the case would still be completable,
    /// the validator would still pass, and Case 6 would quietly stop being
    /// about five things and start being about three.
    ///
    /// It runs the real CaseAssembler and the real CaseDefinition.Validate(),
    /// so it is checking the code the player will actually run, not a model
    /// of it.
    ///
    /// Perfect Puzzle > Check Case 6 Is Winnable
    /// </summary>
    public static class Case06Reachability
    {
        private const string CasePath =
            "Assets/_Project/Data/Cases/Case06/Case06_TheAha.asset";

        private enum Verdict { Valid, Ambiguous, Unsolvable, Thin, Herring, Curve, NoGoal, Other }

        [MenuItem("Perfect Puzzle/Check Case 6 Is Winnable")]
        public static void Check()
        {
            var box = AssetDatabase.LoadAssetAtPath<CaseDefinition>(CasePath);
            if (box == null)
            {
                Debug.LogError("Case 6 is not authored yet. Run Perfect Puzzle > " +
                               "Author Case 6 (The Aha) first.");
                return;
            }

            string[] tray = Case06Authoring.TrayClues;
            string[] cast = Case06Authoring.CastOrder;
            var seen = new Dictionary<Verdict, string>();
            var validSets = new List<string>();
            var validChoices = new List<CaseAssembler.Choices>();
            int tried = 0;

            // The clue/cast space, which is where the real combinatorics are.
            foreach (int size in new[] { 3, 4, 6 })
            {
                foreach (string[] tri in Triples(tray))
                {
                    foreach (string culprit in cast.Take(size))
                    {
                        tried++;
                        var c = new CaseAssembler.Choices
                        {
                            HasGoal = true,
                            CastSize = size,
                            ClueIds = tri.ToList(),
                            CulpritId = culprit,
                            Rounds = 1,
                        };
                        Verdict v = Judge(box, c, out string first);
                        Remember(seen, v, $"cast {size}, {string.Join(" + ", tri)} -> " +
                                          $"{culprit}: {first}");
                        if (v == Verdict.Valid)
                        {
                            validSets.Add($"cast {size}: {string.Join(" + ", tri)} -> {culprit}");
                            validChoices.Add(c);
                        }
                    }
                }
            }

            // The three dimensions that are a choice rather than a search,
            // each checked once in its failing position against a set already
            // known to be sound - so a failure here is the choice's fault and
            // nothing else's.
            if (validChoices.Count > 0)
            {
                CaseAssembler.Choices g = validChoices[0];
                TryOne(box, seen, "no goal chosen",
                       Like(g, x => x.HasGoal = false));
                TryOne(box, seen, "herring with no proof",
                       Like(g, x => { x.HerringClueId = g.ClueIds[0]; x.PlantProof = false; }));
                TryOne(box, seen, "three rounds, one clue earned",
                       Like(g, x => { x.Rounds = 3; x.EarnedClues = 1; }));
            }

            Report(seen, validSets, tried);
        }

        /// <summary>A copy of a known-good set with one thing changed.</summary>
        private static CaseAssembler.Choices Like(CaseAssembler.Choices src,
                                                  System.Action<CaseAssembler.Choices> tweak)
        {
            var c = new CaseAssembler.Choices
            {
                HasGoal = src.HasGoal,
                CastSize = src.CastSize,
                ClueIds = new List<string>(src.ClueIds),
                CulpritId = src.CulpritId,
                HerringClueId = src.HerringClueId,
                PlantProof = src.PlantProof,
                Rounds = src.Rounds,
                EarnedClues = src.EarnedClues,
            };
            tweak(c);
            return c;
        }

        private static void TryOne(CaseDefinition box, Dictionary<Verdict, string> seen,
                                   string label, CaseAssembler.Choices c)
        {
            Verdict v = Judge(box, c, out string first);
            Remember(seen, v, $"{label}: {first}");
        }

        private static Verdict Judge(CaseDefinition box, CaseAssembler.Choices c,
                                     out string firstProblem)
        {
            CaseDefinition built = CaseAssembler.Assemble(box, c, Case06Authoring.ProofClueId);
            List<string> problems;
            try { problems = built.Validate(); }
            finally { Object.DestroyImmediate(built); }

            if (problems.Count == 0) { firstProblem = "sound"; return Verdict.Valid; }
            firstProblem = problems[0];

            string p = problems[0];
            if (p.StartsWith("Ambiguous")) return Verdict.Ambiguous;
            if (p.StartsWith("Unsolvable")) return Verdict.Unsolvable;
            if (p.Contains("ruled out by only")) return Verdict.Thin;
            if (p.Contains("Red herring")) return Verdict.Herring;
            if (p.Contains("do not build on each other")) return Verdict.Curve;
            if (p.Contains("at least two suspects")) return Verdict.NoGoal;
            return Verdict.Other;
        }

        private static void Remember(Dictionary<Verdict, string> seen, Verdict v, string example)
        {
            if (!seen.ContainsKey(v)) seen[v] = example;
        }

        private static IEnumerable<string[]> Triples(string[] all)
        {
            for (int i = 0; i < all.Length; i++)
            for (int j = i + 1; j < all.Length; j++)
            for (int k = j + 1; k < all.Length; k++)
                yield return new[] { all[i], all[j], all[k] };
        }

        private static void Report(Dictionary<Verdict, string> seen, List<string> valid, int tried)
        {
            var wanted = new (Verdict v, string lesson)[]
            {
                (Verdict.Valid, "a puzzle that holds"),
                (Verdict.NoGoal, "case 1 - no question in the room"),
                (Verdict.Unsolvable, "case 1 - every suspect ruled out"),
                (Verdict.Ambiguous, "case 1/3 - more than one answer"),
                (Verdict.Thin, "case 3 - a suspect ruled out only once"),
                (Verdict.Herring, "case 4 - a lie with nothing to expose it"),
                (Verdict.Curve, "case 5 - rounds that do not need each other"),
            };

            var missing = wanted.Where(w => !seen.ContainsKey(w.v)).ToList();
            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"Case 6 reachability: {tried} clue/cast combinations, " +
                          $"{valid.Count} of them sound.");
            foreach ((Verdict v, string lesson) in wanted)
                sb.AppendLine(seen.ContainsKey(v)
                    ? $"  reachable  {lesson}\n               e.g. {seen[v]}"
                    : $"  MISSING    {lesson}");

            if (valid.Count > 0)
            {
                sb.AppendLine("\n  Winning combinations:");
                foreach (string s in valid) sb.AppendLine("    " + s);
            }

            if (missing.Count > 0 || valid.Count == 0)
                Debug.LogError(sb + "\nCase 6 cannot teach every lesson as it stands.");
            else
                Debug.Log(sb.ToString());
        }
    }
}
