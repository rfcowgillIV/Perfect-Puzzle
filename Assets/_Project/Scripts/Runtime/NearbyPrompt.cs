using UnityEngine;
using UnityEngine.UI;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// "Talk to Professor Aha   [E]" — the line every case room shows, for the
    /// two scenes that have no CaseRunner to show it.
    ///
    /// Case 6 and the ending are both one room with one person in it and no
    /// case running, so they were built without the prompt that every other
    /// room has. Walking up to a character gave nothing back: no label, no
    /// sound, no cursor change. The only way to find out that E does anything
    /// is to already know.
    ///
    /// Both times a character would not respond during testing, the first
    /// suspicion was a broken scene, and once it was - but the absence of a
    /// prompt is what made the two cases indistinguishable. The prompt is not
    /// only for the player; it is the thing that tells anyone looking whether
    /// the game can see the character at all.
    ///
    /// It hides while a panel is open, because a conversation is not a moment
    /// to be told you could start one.
    /// </summary>
    public class NearbyPrompt : MonoBehaviour
    {
        public PlayerController player;
        public Text label;

        [Tooltip("Hidden while this is showing - the builder or ending panel.")]
        public GameObject hideWhileOpen;

        [Tooltip("Shown when nothing is near. Leave empty for no standing line.")]
        [TextArea]
        public string fallback = "";

        private void Update()
        {
            if (label == null || player == null) return;

            bool busy = hideWhileOpen != null && hideWhileOpen.activeSelf;

            // Nothing to say while he is down on one knee, and it would be
            // written across his boots.
            if (player.Kneeling) { label.text = string.Empty; return; }

            NpcController near = busy ? null : player.NearestNpc;

            // Assigned unconditionally. The case rooms' version of this once
            // cleared the line only when the text ended in "[E]", so a stale
            // "Added to the notebook..." sat on screen indefinitely - which
            // cost twenty minutes of believing a clue was unreachable.
            // Falling back to a standing line rather than to nothing. Coming
            // home from the last case, the only thing on screen was an empty
            // room: the prompt appears when you are ALREADY beside him, which
            // is no use to somebody wondering where to go.
            label.text = near != null ? near.Prompt : (busy ? string.Empty : fallback);
        }
    }
}
