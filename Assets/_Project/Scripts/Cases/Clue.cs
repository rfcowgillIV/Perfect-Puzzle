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
    }
}
