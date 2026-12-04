using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PerfectPuzzle.Cases
{
    public enum ConstraintKind
    {
        /// <summary>itemA must sit in the first or last slot.</summary>
        AtEnd,
        /// <summary>itemA must sit in slotIndex.</summary>
        AtPosition,
        /// <summary>itemA and itemB must not be next to each other.</summary>
        NotAdjacent,
        /// <summary>itemA and itemB must be next to each other.</summary>
        Adjacent,
        /// <summary>itemA must sit somewhere left of itemB.</summary>
        LeftOf
    }

    [Serializable]
    public class ArrangementConstraint
    {
        public ConstraintKind kind;
        public string itemA;
        public string itemB;
        public int slotIndex;

        [TextArea(1, 2)]
        [Tooltip("How this rule is phrased to the player, e.g. 'The red tile may not touch the blue tile.'")]
        public string playerFacing;

        public bool IsSatisfiedBy(IList<string> order)
        {
            int a = order.IndexOf(itemA);
            int b = string.IsNullOrEmpty(itemB) ? -1 : order.IndexOf(itemB);

            switch (kind)
            {
                case ConstraintKind.AtEnd:
                    return a == 0 || a == order.Count - 1;
                case ConstraintKind.AtPosition:
                    return a == slotIndex;
                case ConstraintKind.NotAdjacent:
                    return a < 0 || b < 0 || Mathf.Abs(a - b) != 1;
                case ConstraintKind.Adjacent:
                    return a >= 0 && b >= 0 && Mathf.Abs(a - b) == 1;
                case ConstraintKind.LeftOf:
                    return a >= 0 && b >= 0 && a < b;
                default:
                    return false;
            }
        }

        public override string ToString() =>
            kind switch
            {
                ConstraintKind.AtEnd => $"{itemA} at an end",
                ConstraintKind.AtPosition => $"{itemA} in slot {slotIndex}",
                ConstraintKind.NotAdjacent => $"{itemA} not next to {itemB}",
                ConstraintKind.Adjacent => $"{itemA} next to {itemB}",
                ConstraintKind.LeftOf => $"{itemA} left of {itemB}",
                _ => kind.ToString()
            };
    }

    /// <summary>
    /// "Arrange these under these rules" - Case 2, the tiles Captain Constraint
    /// guards.
    ///
    /// The validator brute-forces every possible arrangement and counts how many
    /// satisfy all the constraints. With a handful of items that is trivial to do
    /// and it catches the failure a human reviewer misses: a set of rules that is
    /// ALSO satisfied by the mirror image of the intended answer.
    ///
    /// That is not hypothetical. Case 2's original rules - green at an end, red not
    /// touching blue - had exactly that flaw, and it was only caught by writing the
    /// spec out by hand. This class makes catching it automatic.
    /// </summary>
    [CreateAssetMenu(fileName = "Puzzle_Arrangement_", menuName = "Perfect Puzzle/Puzzle/Arrangement")]
    public class ArrangementPuzzle : PuzzleDefinition
    {
        public override string PuzzleKind => "Arrangement";

        /// <summary>Guard against a combinatorial explosion in the editor.</summary>
        private const int MaxItems = 7;

        [Tooltip("The pieces to arrange, by id. Slot count equals item count.")]
        public string[] items;

        public ArrangementConstraint[] constraints;

        [Tooltip("The intended solution, left to right.")]
        public string[] solution;

        public override IEnumerable<string> AnswerIds => items ?? Enumerable.Empty<string>();

        public override List<string> Validate(CaseDefinition owner)
        {
            var problems = new List<string>();

            if (items == null || items.Length < 2)
            {
                problems.Add("Arrangement puzzle needs at least two items.");
                return problems;
            }

            if (items.Length > MaxItems)
            {
                problems.Add($"{items.Length} items is too many to check exhaustively " +
                             $"(limit {MaxItems}). Split the puzzle or raise the limit knowingly.");
                return problems;
            }

            if (items.Distinct().Count() != items.Length)
                problems.Add("Item ids must be unique.");

            if (constraints == null || constraints.Length == 0)
            {
                problems.Add("No constraints: every arrangement is valid.");
                return problems;
            }

            foreach (ArrangementConstraint c in constraints)
            {
                if (c == null) { problems.Add("A constraint slot is empty."); continue; }

                if (!items.Contains(c.itemA))
                    problems.Add($"Constraint '{c}' refers to unknown item '{c.itemA}'.");

                bool needsB = c.kind == ConstraintKind.NotAdjacent ||
                              c.kind == ConstraintKind.Adjacent ||
                              c.kind == ConstraintKind.LeftOf;
                if (needsB && !items.Contains(c.itemB))
                    problems.Add($"Constraint '{c}' refers to unknown item '{c.itemB}'.");

                if (string.IsNullOrWhiteSpace(c.playerFacing))
                    problems.Add($"Constraint '{c}' has no player-facing wording.");
            }

            // Exhaustive search: count every arrangement that satisfies all rules.
            List<List<string>> valid = Permutations(items.ToList())
                .Where(order => constraints.Where(c => c != null).All(c => c.IsSatisfiedBy(order)))
                .ToList();

            if (valid.Count == 0)
            {
                problems.Add("Unsolvable: no arrangement satisfies all the constraints.");
            }
            else if (valid.Count > 1)
            {
                IEnumerable<string> shown = valid.Take(4).Select(v => string.Join("-", v));
                problems.Add(
                    $"Ambiguous: {valid.Count} arrangements satisfy these rules " +
                    $"({string.Join("  |  ", shown)}{(valid.Count > 4 ? "  | ..." : "")}). " +
                    "Add a constraint that rules out all but one - a mirrored solution is " +
                    "the usual culprit.");
            }
            else if (solution == null || !valid[0].SequenceEqual(solution))
            {
                problems.Add($"The only valid arrangement is '{string.Join("-", valid[0])}' " +
                             $"but solution is set to " +
                             $"'{(solution == null ? "(none)" : string.Join("-", solution))}'.");
            }

            return problems;
        }

        private static IEnumerable<List<string>> Permutations(List<string> source)
        {
            if (source.Count <= 1)
            {
                yield return new List<string>(source);
                yield break;
            }

            for (int i = 0; i < source.Count; i++)
            {
                string head = source[i];
                var rest = new List<string>(source);
                rest.RemoveAt(i);

                foreach (List<string> tail in Permutations(rest))
                {
                    tail.Insert(0, head);
                    yield return tail;
                }
            }
        }
    }
}
