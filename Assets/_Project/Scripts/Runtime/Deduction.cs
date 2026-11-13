using System.Linq;
using PerfectPuzzle.Cases;

namespace PerfectPuzzle.Runtime
{
    public readonly struct AccusationResult
    {
        public readonly bool Correct;

        /// <summary>
        /// On a wrong answer this names the clue that contradicts the choice.
        /// Fairness rule 4: never just "wrong".
        /// </summary>
        public readonly string Explanation;

        public AccusationResult(bool correct, string explanation)
        {
            Correct = correct;
            Explanation = explanation;
        }
    }

    public static class Deduction
    {
        public static AccusationResult Accuse(CaseDefinition def, string suspectId)
        {
            var puzzle = def != null ? def.puzzle as DeductionPuzzle : null;
            if (puzzle == null || string.IsNullOrEmpty(suspectId))
                return new AccusationResult(false, string.Empty);

            if (suspectId == puzzle.correctSuspectId)
                return new AccusationResult(true, string.Empty);

            // Prefer the authored response, which is written to name a clue.
            WrongAnswerResponse authored = puzzle.wrongAnswerResponses?
                .FirstOrDefault(r => r != null && r.suspectId == suspectId);

            if (authored != null && !string.IsNullOrWhiteSpace(authored.response))
                return new AccusationResult(false, authored.response);

            // Fallback: derive the contradiction from the clue data, so a missing
            // authored line still never produces a bare "wrong".
            Clue contradicting = def.clues?
                .FirstOrDefault(c => c != null && c.eliminates != null &&
                                     c.eliminates.Contains(suspectId));

            string explanation = contradicting != null
                ? $"That doesn't fit: {contradicting.description}"
                : "Something here doesn't add up. Check the notebook again.";

            return new AccusationResult(false, explanation);
        }

        /// <summary>The multiple-choice equivalent, for cases like Case 1.</summary>
        public static AccusationResult Choose(CaseDefinition def, string optionId)
        {
            var puzzle = def != null ? def.puzzle as MultipleChoicePuzzle : null;
            if (puzzle == null || string.IsNullOrEmpty(optionId))
                return new AccusationResult(false, string.Empty);

            if (optionId == puzzle.correctOptionId)
                return new AccusationResult(true, string.Empty);

            ChoiceOption picked = puzzle.options?
                .FirstOrDefault(o => o != null && o.optionId == optionId);

            string explanation = picked != null && !string.IsNullOrWhiteSpace(picked.rebuttal)
                ? picked.rebuttal
                : "Something rules that out. Check the notebook again.";

            return new AccusationResult(false, explanation);
        }
    }
}
