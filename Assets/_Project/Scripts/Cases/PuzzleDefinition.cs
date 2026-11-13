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
        /// Returns everything wrong with this puzzle. An empty list means sound.
        /// The owning case is passed in because most checks need its clue list.
        /// </summary>
        public abstract List<string> Validate(CaseDefinition owner);
    }
}
