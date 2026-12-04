using UnityEngine;

namespace PerfectPuzzle.Cases
{
    public enum ClueKind
    {
        Physical,
        Testimony,
        Document,
        Observation
    }

    /// <summary>
    /// A single piece of evidence. A clue eliminates zero or more suspects.
    /// The set of eliminations across all clues is what makes a case solvable,
    /// and is what CaseValidator checks.
    /// </summary>
    [CreateAssetMenu(fileName = "Clue_", menuName = "Perfect Puzzle/Clue")]
    public class Clue : ScriptableObject
    {
        [Tooltip("Stable id, unique within a case. Used by the case board and save data.")]
        public string clueId;

        [Tooltip("Short label shown on the clue card.")]
        public string title;

        [TextArea(2, 4)]
        [Tooltip("What the clue actually says to the player.")]
        public string description;

        public ClueKind kind;

        [Tooltip("Where in the scene the player finds this. Narrative only.")]
        public string foundWhere;

        public Sprite icon;

        [Tooltip("Ids this clue rules OUT - suspects in a deduction, options in a multiple choice. Leave empty for colour/flavour clues.")]
        public string[] eliminates;

        [Tooltip("If true, the case cannot be solved without collecting this clue.")]
        public bool required = true;

        [Tooltip("True when this clue is handed over by solving an earlier round rather " +
                 "than found in the room. It still counts as evidence - it is simply " +
                 "earned instead of discovered.")]
        public bool awardedOnSolve;

        [Tooltip("Id of the clue that proves this one misleading. Set this to make a red " +
                 "herring: its eliminations are FALSE, and the named clue is how the player " +
                 "can find that out. Leave empty for an honest clue.")]
        public string discreditedBy;

        /// <summary>
        /// A red herring is a clue whose eliminations are lies. It is only fair if
        /// something else in the case can expose it, which is exactly what
        /// discreditedBy names - so the two are the same field.
        /// </summary>
        public bool IsRedHerring => !string.IsNullOrEmpty(discreditedBy);
    }
}
