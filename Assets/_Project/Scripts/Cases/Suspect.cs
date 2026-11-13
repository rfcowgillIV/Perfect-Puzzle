using UnityEngine;

namespace PerfectPuzzle.Cases
{
    /// <summary>
    /// Someone who could have done it. Facts are what the player learns by talking
    /// to them, and are the things clues contradict.
    /// </summary>
    [CreateAssetMenu(fileName = "Suspect_", menuName = "Perfect Puzzle/Suspect")]
    public class Suspect : ScriptableObject
    {
        [Tooltip("Stable id, unique within a case. Referenced by Clue.eliminates.")]
        public string suspectId;

        public string displayName;

        [TextArea(2, 4)]
        [Tooltip("What the player learns by talking to them.")]
        public string facts;

        public Sprite portrait;
    }
}
