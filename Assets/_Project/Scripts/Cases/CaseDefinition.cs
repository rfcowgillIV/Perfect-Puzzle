using System;
using System.Collections.Generic;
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
    }
}
