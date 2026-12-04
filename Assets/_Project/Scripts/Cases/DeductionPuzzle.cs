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

        public override IEnumerable<string> AnswerIds =>
            suspects?.Where(s => s != null).Select(s => s.suspectId) ?? Enumerable.Empty<string>();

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

            Clue[] clues = owner.clues?.Where(c => c != null).ToArray() ?? Array.Empty<Clue>();

            // Two different readings of the same evidence.
            //
            // "True" is what a player who has seen through every red herring knows.
            // "Believed" is what a player holding every clue at face value thinks.
            // A case has to be solvable under the first and misleading under the
            // second; checking only one of them is how an unfair case ships.
            // Ids that belong to a different round of the same case are not
            // typos. In Case 5 the clues that rule out the empty tray and the
            // welded box name options from round one; this round has never heard
            // of them and must not report them as mistyped suspects.
            var elsewhere = new HashSet<string>(
                owner.Rounds.Where(r => r != null && r != this).SelectMany(r => r.AnswerIds));

            Dictionary<string, int> trueEliminations =
                Count(clues.Where(c => !c.IsRedHerring), ids, elsewhere, problems);
            Dictionary<string, int> believedEliminations = Count(clues, ids, elsewhere, null);

            List<string> survivors = ids.Where(id => trueEliminations[id] == 0).ToList();
            List<string> believedSurvivors = ids.Where(id => believedEliminations[id] == 0).ToList();

            if (survivors.Count == 0)
                problems.Add("Unsolvable: every suspect is eliminated.");
            else if (survivors.Count > 1)
                problems.Add($"Ambiguous: {survivors.Count} suspects survive all clues " +
                             $"({string.Join(", ", survivors)}). A case must have one answer.");
            else if (survivors[0] != correctSuspectId)
                problems.Add($"correctSuspectId is '{correctSuspectId}' but the clues point " +
                             $"to '{survivors[0]}'.");

            ValidateRedHerrings(clues, believedSurvivors, correctSuspectId, problems);

            foreach (string id in ids)
            {
                if (id == correctSuspectId) continue;

                int count = trueEliminations[id];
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

        private static Dictionary<string, int> Count(IEnumerable<Clue> clues, List<string> ids,
                                                     HashSet<string> answeredElsewhere,
                                                     List<string> problems)
        {
            var counts = ids.ToDictionary(id => id, _ => 0);

            foreach (Clue c in clues)
            {
                if (!c.required || c.eliminates == null) continue;
                foreach (string target in c.eliminates.Distinct())
                {
                    if (counts.ContainsKey(target)) counts[target]++;
                    else if (!answeredElsewhere.Contains(target))
                        problems?.Add($"Clue '{c.clueId}' eliminates '{target}', which is not a " +
                                      "suspect here and not an answer to any other round.");
                }
            }

            return counts;
        }

        /// <summary>
        /// Misdirection is only fair when the player can see through it, and it is
        /// only misdirection when it actually bites. Both are checkable.
        ///
        /// The second rule is the interesting one. A red herring has to remove the
        /// true culprit from the board - otherwise a player taking every clue at
        /// face value still reaches the right answer, and the "herring" is a
        /// decoration that cost the player nothing but reading time.
        ///
        /// Note what this does NOT require: that believing the herring leads to a
        /// single wrong suspect. It cannot, because every wrong suspect already has
        /// to be ruled out twice over (the redundancy rule), so there is no room
        /// for a clean false accusation. Believing the herring leaves nobody
        /// standing instead - the player hits a wall, realises something they hold
        /// must be wrong, and goes looking for which. That is a better lesson than
        /// a gotcha, and it is why these two rules can coexist.
        /// </summary>
        private static void ValidateRedHerrings(Clue[] clues, List<string> believedSurvivors,
                                                string correctSuspect, List<string> problems)
        {
            Clue[] herrings = clues.Where(c => c.IsRedHerring).ToArray();
            if (herrings.Length == 0) return;

            foreach (Clue herring in herrings)
            {
                Clue discreditor = clues.FirstOrDefault(c => c.clueId == herring.discreditedBy);

                if (discreditor == null)
                {
                    problems.Add($"Red herring '{herring.clueId}' says it is discredited by " +
                                 $"'{herring.discreditedBy}', which is not a clue in this case. " +
                                 "A herring the player cannot see through is just a lie.");
                    continue;
                }

                if (!discreditor.required)
                    problems.Add($"Clue '{discreditor.clueId}' discredits red herring " +
                                 $"'{herring.clueId}' but is not required, so the case can be " +
                                 "reached with no way to see through the herring.");

                if (discreditor.IsRedHerring)
                    problems.Add($"Red herring '{herring.clueId}' is discredited by " +
                                 $"'{discreditor.clueId}', which is itself a red herring. " +
                                 "Nothing in the chain can be trusted.");

                if (herring.eliminates == null || herring.eliminates.Length == 0)
                    problems.Add($"Red herring '{herring.clueId}' eliminates nobody, so it " +
                                 "misleads nobody. Either give it a false elimination or " +
                                 "clear discreditedBy.");
            }

            if (believedSurvivors.Contains(correctSuspect))
                problems.Add("The red herrings do not bite: a player who believes every clue " +
                             "still arrives at the correct suspect. A herring has to remove the " +
                             "true answer from the board, or it is only decoration.");
        }
    }
}
