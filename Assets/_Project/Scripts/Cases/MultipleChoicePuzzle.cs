using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PerfectPuzzle.Cases
{
    [Serializable]
    public class ChoiceOption
    {
        public string optionId;

        [TextArea(1, 2)]
        public string text;

        [TextArea(2, 3)]
        [Tooltip("Shown when this wrong option is picked. Must name the clue that rules it out. Leave empty on the correct option.")]
        public string rebuttal;
    }

    /// <summary>
    /// "What are we actually trying to do?" - the player picks one option, and the
    /// wrong ones are ruled out by clues they have already read. Used by Case 1.
    ///
    /// Same fairness contract as a deduction: exactly one option may survive, and
    /// every wrong option must be killed by a specific clue rather than by taste.
    /// </summary>
    [CreateAssetMenu(fileName = "Puzzle_Choice_", menuName = "Perfect Puzzle/Puzzle/Multiple Choice")]
    public class MultipleChoicePuzzle : PuzzleDefinition
    {
        public override string PuzzleKind => "MultipleChoice";

        public ChoiceOption[] options;

        public string correctOptionId;

        public override IEnumerable<string> AnswerIds =>
            options?.Where(o => o != null).Select(o => o.optionId) ?? Enumerable.Empty<string>();

        public override List<string> Validate(CaseDefinition owner)
        {
            var problems = new List<string>();

            if (string.IsNullOrWhiteSpace(question))
                problems.Add("Multiple choice puzzle has no question.");

            if (options == null || options.Length < 2)
            {
                problems.Add("Needs at least two options.");
                return problems;
            }

            var ids = new List<string>();
            foreach (ChoiceOption o in options)
            {
                if (o == null) { problems.Add("An option slot is empty."); continue; }
                if (string.IsNullOrWhiteSpace(o.optionId))
                    problems.Add("An option has no optionId.");
                else if (ids.Contains(o.optionId))
                    problems.Add($"Duplicate optionId '{o.optionId}'.");
                else
                    ids.Add(o.optionId);

                if (string.IsNullOrWhiteSpace(o.text))
                    problems.Add($"Option '{o.optionId}' has no text.");
            }

            if (!ids.Contains(correctOptionId))
                problems.Add($"correctOptionId '{correctOptionId}' is not one of the options.");

            // A clue "eliminates" an option by naming its id, exactly as it names a
            // suspect id in a deduction.
            var eliminations = ids.ToDictionary(id => id, _ => 0);
            foreach (Clue c in owner.clues ?? Array.Empty<Clue>())
            {
                if (c == null || !c.required || c.eliminates == null) continue;
                foreach (string target in c.eliminates.Distinct())
                    if (eliminations.ContainsKey(target)) eliminations[target]++;
            }

            List<string> survivors = ids.Where(id => eliminations[id] == 0).ToList();

            if (survivors.Count == 0)
                problems.Add("Unsolvable: every option is eliminated by a clue.");
            else if (survivors.Count > 1)
                problems.Add($"Ambiguous: {survivors.Count} options survive " +
                             $"({string.Join(", ", survivors)}). Each wrong option needs a clue " +
                             "that rules it out.");
            else if (survivors[0] != correctOptionId)
                problems.Add($"correctOptionId is '{correctOptionId}' but the clues leave " +
                             $"'{survivors[0]}'.");

            foreach (ChoiceOption o in options)
            {
                if (o == null || o.optionId == correctOptionId) continue;
                if (string.IsNullOrWhiteSpace(o.rebuttal))
                    problems.Add($"Option '{o.optionId}' has no rebuttal naming the clue that " +
                                 "rules it out.");
            }

            return problems;
        }
    }
}
