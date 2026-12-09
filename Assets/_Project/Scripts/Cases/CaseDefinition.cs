using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PerfectPuzzle.Cases
{
    /// <summary>
    /// One complete case: what it teaches, the clues the player collects, and the
    /// puzzle those clues feed.
    ///
    /// The puzzle is a separate asset because the six cases teach six concepts and
    /// need different puzzle shapes. The case owns everything common to all of
    /// them - clues, hints, pacing - and delegates correctness to the puzzle.
    /// </summary>
    [CreateAssetMenu(fileName = "Case_", menuName = "Perfect Puzzle/Case")]
    public class CaseDefinition : ScriptableObject
    {
        [Header("Identity")]
        public string caseId;
        public string title;

        [Tooltip("The single puzzle concept this case teaches.")]
        public string teaches;

        /// <summary>
        /// True for Case 6's tray of parts, which is not a case.
        ///
        /// It holds six suspects, seven clues and no answer, because the
        /// player supplies the answer. Run the validator over it and it fails
        /// every rule in the book - correctly, since a box of parts is not a
        /// puzzle - so anything that sweeps every CaseDefinition has to know
        /// to leave it alone. What checks Case 6 is Case06Reachability, which
        /// assembles real cases out of this and validates those.
        /// </summary>
        [Tooltip("Case 6's tray of parts. Not a case: the player builds the case from it.")]
        public bool isIngredientBox;

        [Header("Evidence")]
        [Tooltip("Everything the player can collect. A clue rules out suspects or options by id.")]
        public Clue[] clues;

        [Header("Puzzle")]
        [Tooltip("Deduction, multiple choice, arrangement - whichever this case needs. " +
                 "Leave empty and fill 'rounds' instead for a case played in several parts.")]
        public PuzzleDefinition puzzle;

        [Tooltip("For a case played as several puzzles in sequence. When this has " +
                 "anything in it, it wins and 'puzzle' is ignored.")]
        public PuzzleDefinition[] rounds;

        [Header("Fairness")]
        [Tooltip("Three steps: nudge, bigger nudge, near-answer. Never the answer itself.")]
        [TextArea(2, 3)]
        public string[] hintLadder = new string[3];

        [Tooltip("Seconds a player may be stuck before the first hint is offered.")]
        public float secondsBeforeHintOffered = 120f;

        /// <summary>
        /// The puzzles this case is played as, in order.
        ///
        /// Cases 1-4 are one puzzle each and were authored against the single
        /// 'puzzle' field. Rather than migrate four assets and every reference to
        /// them, a single puzzle is simply a case with one round. Everything
        /// downstream - the runner, the validator - reads this and stops caring
        /// which field it came from.
        /// </summary>
        public IReadOnlyList<PuzzleDefinition> Rounds
        {
            get
            {
                if (_rounds != null) return _rounds;

                if (rounds != null && rounds.Length > 0) _rounds = rounds;
                else if (puzzle != null) _rounds = new[] { puzzle };
                else _rounds = Array.Empty<PuzzleDefinition>();

                return _rounds;
            }
        }

        // Rebuilt on demand rather than cached forever: an editor script that
        // edits a case asset and validates it in the same domain would otherwise
        // check the version it loaded rather than the version it just wrote.
        [NonSerialized] private PuzzleDefinition[] _rounds;

        private void OnValidate() => _rounds = null;
        private void OnEnable() => _rounds = null;

        /// <summary>
        /// Everything wrong with this case. An empty list means it is sound.
        ///
        /// This lives on the case rather than in the editor's CaseValidator
        /// because Case 6 needs it at RUNTIME: the player builds a puzzle and
        /// Professor Aha judges it by running these same rules and reading the
        /// results aloud. A second copy of the rules for him to use would be a
        /// second copy to keep in step, and the first time they disagreed the
        /// game would be teaching one thing and checking another.
        ///
        /// So there is exactly one set of rules, and the editor menu item is a
        /// thin wrapper that prints what this returns.
        /// </summary>
        public List<string> Validate()
        {
            var problems = new List<string>();

            if (string.IsNullOrWhiteSpace(this.teaches))
                problems.Add("'teaches' is empty. Every case must teach exactly one concept.");

            if (this.clues == null || this.clues.Length == 0)
            {
                problems.Add("Has no clues.");
            }
            else
            {
                var clueIds = new List<string>();
                foreach (Clue c in this.clues)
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

            if (this.hintLadder == null || this.hintLadder.Length != 3)
            {
                problems.Add("Hint ladder must have exactly 3 steps.");
            }
            else
            {
                for (int i = 0; i < 3; i++)
                    if (string.IsNullOrWhiteSpace(this.hintLadder[i]))
                        problems.Add($"Hint step {i + 1} is empty.");
            }

            IReadOnlyList<PuzzleDefinition> rounds = Rounds;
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
                    ? rounds[i].Validate(this)
                    : rounds[i].Validate(this).Select(p => $"Round {i + 1}: {p}"));
            }

            ValidateRounds(rounds, problems);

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
        private void ValidateRounds(IReadOnlyList<PuzzleDefinition> rounds,
                                    List<string> problems)
        {
            Clue[] clues = this.clues?.Where(c => c != null).ToArray() ?? System.Array.Empty<Clue>();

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
                stripped.caseId = caseId;
                stripped.title = title;
                stripped.teaches = teaches;
                stripped.hintLadder = hintLadder;
                stripped.clues = clues.Where(c => !c.awardedOnSolve).ToArray();

                // The rounds come across too. Without them the stripped case has
                // no vocabulary, so a clue naming another round's answer id reads
                // as a typo - and the round would then "fail" for a reason
                // created by the stripping, which would pass this rule for
                // exactly the wrong reason.
                stripped.rounds = this.rounds;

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
#if UNITY_EDITOR
                UnityEngine.Object.DestroyImmediate(stripped);
#else
                UnityEngine.Object.Destroy(stripped);
#endif
            }
        }

    }
}
