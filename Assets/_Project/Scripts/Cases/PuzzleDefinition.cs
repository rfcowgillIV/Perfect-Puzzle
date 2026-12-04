using System.Collections.Generic;
using UnityEngine;

namespace PerfectPuzzle.Cases
{
    /// <summary>
    /// The puzzle at the heart of a case.
    ///
    /// Cases teach different concepts and so need different kinds of puzzle:
    /// Case 1 asks the player to pick the right goal, Case 2 arranges tiles under
    /// constraints, Case 3 eliminates suspects with clues. Rather than bending one
    /// shape to fit all three, each kind is its own asset type and carries its own
    /// correctness rules.
    ///
    /// Every puzzle type must be able to prove it has exactly one solution. That is
    /// not a nicety: a puzzle with two valid answers is the fastest way to make a
    /// player feel cheated, and it is the bug that nearly shipped in Case 2.
    /// </summary>
    public abstract class PuzzleDefinition : ScriptableObject
    {
        /// <summary>Short label for logs and the inspector.</summary>
        public abstract string PuzzleKind { get; }

        /// <summary>
        /// What the character actually says when they put the puzzle to the
        /// player. Lives on the base because every kind of puzzle has to be asked
        /// out loud by someone - a puzzle that appears with no one introducing it
        /// reads as a menu, not a scene.
        /// </summary>
        [TextArea(1, 3)]
        public string question;

        /// <summary>
        /// What that character says when the player gets it right. Data, not code:
        /// the runner presents any case, so it has no business knowing that Gola
        /// is the one who reacts in Case 1.
        /// </summary>
        [TextArea(1, 3)]
        public string solvedLine;

        /// <summary>
        /// Clue ids this round hands the player when it is solved.
        ///
        /// This is what makes a multi-round case more than several cases stapled
        /// together. Round 1's answer becomes evidence; round 3 cannot be solved
        /// without it. Each named clue must be in the owning case's clue list and
        /// marked awardedOnSolve, so it is not also lying on a table somewhere.
        ///
        /// Empty for a single-round case, which is every case but the fifth.
        /// </summary>
        public string[] grantsClueIds;

        /// <summary>
        /// Every id an answer to this puzzle could be: suspects, options, items.
        ///
        /// Needed because a clue's `eliminates` is a flat list of ids and, in a
        /// case played in rounds, those ids belong to different rounds. A
        /// deduction scanning the whole case's clues sees the ids of a choice
        /// round and cannot otherwise tell them from a mistyped suspect name.
        /// </summary>
        public abstract IEnumerable<string> AnswerIds { get; }

        /// <summary>
        /// Returns everything wrong with this puzzle. An empty list means sound.
        /// The owning case is passed in because most checks need its clue list.
        /// </summary>
        public abstract List<string> Validate(CaseDefinition owner);
    }
}
