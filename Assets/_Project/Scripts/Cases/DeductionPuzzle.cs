using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PerfectPuzzle.Cases
{
    [Serializable]
    public class WrongAnswerResponse
    {
        public string suspectId;

        [TextArea(2, 3)]
        [Tooltip("Must name the clue that contradicts this choice. Never just 'wrong'.")]
        public string response;
    }

    /// <summary>
    /// "Who did it?" - the player eliminates suspects using clues until one remains.
    /// Used by Case 3 and the later cases that build on it.
    /// </summary>
    [CreateAssetMenu(fileName = "Puzzle_Deduction_", menuName = "Perfect Puzzle/Puzzle/Deduction")]
    public class DeductionPuzzle : PuzzleDefinition
    {
        public override string PuzzleKind => "Deduction";

        /// <summary>
        /// How many independent clues must rule out each wrong suspect. Two means a
        /// player who misses one clue can still reach the answer.
        /// </summary>
        public const int RequiredRedundancy = 2;

        public Suspect[] suspects;

        [Tooltip("The suspect id that survives every clue's eliminations.")]
        public string correctSuspectId;

        [Tooltip("One per wrong suspect, naming the clue that rules them out.")]
        public WrongAnswerResponse[] wrongAnswerResponses;

        public override List<string> Validate(CaseDefinition owner)
        {
            var problems = new List<string>();

            if (suspects == null || suspects.Length < 2)
            {
                problems.Add("Deduction puzzle needs at least two suspects.");
                return problems;
            }

            var ids = new List<string>();
            foreach (Suspect s in suspects)
            {
                if (s == null) { problems.Add("A suspect slot is empty."); continue; }
                if (string.IsNullOrWhiteSpace(s.suspectId))
                    problems.Add($"Suspect '{s.name}' has no suspectId.");
                else if (ids.Contains(s.suspectId))
                    problems.Add($"Duplicate suspectId '{s.suspectId}'.");
                else
                    ids.Add(s.suspectId);
            }

            // Count the required clues that rule each suspect out.
            var eliminations = ids.ToDictionary(id => id, _ => 0);
            foreach (Clue c in owner.clues ?? Array.Empty<Clue>())
            {
                if (c == null || !c.required || c.eliminates == null) continue;
                foreach (string target in c.eliminates.Distinct())
                {
                    if (eliminations.ContainsKey(target)) eliminations[target]++;
                    else problems.Add($"Clue '{c.clueId}' eliminates unknown suspect '{target}'.");
                }
            }

            List<string> survivors = ids.Where(id => eliminations[id] == 0).ToList();

            if (survivors.Count == 0)
                problems.Add("Unsolvable: every suspect is eliminated.");
            else if (survivors.Count > 1)
                problems.Add($"Ambiguous: {survivors.Count} suspects survive all clues " +
                             $"({string.Join(", ", survivors)}). A case must have one answer.");
            else if (survivors[0] != correctSuspectId)
                problems.Add($"correctSuspectId is '{correctSuspectId}' but the clues point " +
                             $"to '{survivors[0]}'.");

            foreach (string id in ids)
            {
                if (id == correctSuspectId) continue;

                int count = eliminations[id];
                if (count > 0 && count < RequiredRedundancy)
                    problems.Add($"Suspect '{id}' is ruled out by only {count} clue. Needs " +
                                 $"{RequiredRedundancy}, so missing one clue doesn't block the case.");

                bool hasResponse = wrongAnswerResponses != null &&
                                   wrongAnswerResponses.Any(r => r != null && r.suspectId == id &&
                                                                 !string.IsNullOrWhiteSpace(r.response));
                if (!hasResponse)
                    problems.Add($"No wrong-answer response for suspect '{id}'.");
            }

            return problems;
        }
    }
}
