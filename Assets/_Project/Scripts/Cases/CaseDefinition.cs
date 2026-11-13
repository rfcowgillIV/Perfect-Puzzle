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
        [Tooltip("Deduction, multiple choice, arrangement - whichever this case needs.")]
        public PuzzleDefinition puzzle;

        [Header("Fairness")]
        [Tooltip("Three steps: nudge, bigger nudge, near-answer. Never the answer itself.")]
        [TextArea(2, 3)]
        public string[] hintLadder = new string[3];

        [Tooltip("Seconds a player may be stuck before the first hint is offered.")]
        public float secondsBeforeHintOffered = 120f;
    }
}
