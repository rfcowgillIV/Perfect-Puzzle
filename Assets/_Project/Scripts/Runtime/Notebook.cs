using System;
using System.Collections.Generic;
using System.Linq;
using PerfectPuzzle.Cases;
using UnityEngine;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// What the player has found so far in the current case.
    ///
    /// Fairness rule 1: every clue needed for a deduction must be visible here
    /// when the deduction is asked for. CanAttemptSolution() is what enforces it.
    /// </summary>
    public class Notebook : MonoBehaviour
    {
        [SerializeField] private CaseDefinition currentCase;

        private readonly List<Clue> collected = new List<Clue>();

        public event Action<Clue> ClueCollected;
        public event Action SolutionUnlocked;

        public CaseDefinition CurrentCase => currentCase;
        public IReadOnlyList<Clue> Collected => collected;

        public void BeginCase(CaseDefinition def)
        {
            currentCase = def;
            collected.Clear();
        }

        public bool Has(Clue clue) => clue != null && collected.Contains(clue);

        public bool Collect(Clue clue)
        {
            if (clue == null || collected.Contains(clue)) return false;

            collected.Add(clue);
            ClueCollected?.Invoke(clue);

            if (CanAttemptSolution()) SolutionUnlocked?.Invoke();
            return true;
        }

        /// <summary>
        /// True once every required clue is in the notebook. The player is never
        /// asked to deduce from evidence they could not have seen.
        /// </summary>
        public bool CanAttemptSolution()
        {
            if (currentCase == null || currentCase.clues == null) return false;

            return currentCase.clues
                .Where(Gating)
                .All(collected.Contains);
        }

        public IEnumerable<Clue> MissingRequiredClues()
        {
            if (currentCase == null || currentCase.clues == null)
                return Enumerable.Empty<Clue>();

            return currentCase.clues
                .Where(c => Gating(c) && !collected.Contains(c));
        }

        /// <summary>
        /// Clues that must be in hand before the player may attempt a solution.
        ///
        /// Required, and findable. A clue awarded by solving an earlier round is
        /// required evidence but cannot be held yet, so gating on it would lock
        /// the player out of the very round that hands it over.
        /// </summary>
        private static bool Gating(Clue c) => c != null && c.required && !c.awardedOnSolve;
        }
    }
}
