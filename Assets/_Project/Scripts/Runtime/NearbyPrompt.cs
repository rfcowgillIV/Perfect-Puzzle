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
        public GameObject orThis;

        [Tooltip("Shown when nothing is near. Leave empty for no standing line.")]
        [TextArea]
        public string fallback = "";

        /// <summary>Said whoever is near, while there is something in his hands. Null for nothing.</summary>
        [System.NonSerialized] public string instead;

        /// <summary>The standing line matters as much as whatever he is next to, so they take turns.</summary>
        [System.NonSerialized] public bool takeTurns;

        private void Update()
        {
            if (label == null || player == null) return;

            bool busy = (hideWhileOpen != null && hideWhileOpen.activeSelf) || (orThis != null && orThis.activeSelf);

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
            label.text = !busy && instead != null ? instead : near != null ? near.Prompt : (busy ? string.Empty : fallback);
            // Somebody who is always there is not news. If there is anything else to say, say that.
            if (near != null && near.tagsAlong && instead == null && !string.IsNullOrEmpty(fallback)) label.text = fallback;
            // Nor is a dog, who is at his heels more often than not. That line was hidden behind "Pet Ollie" in four
            // rooms out of six. But it is how anybody knows he can be petted, so they take turns.
            else if (near != null && (near.isPet || takeTurns) && instead == null && !busy && !string.IsNullOrEmpty(fallback) && Mathf.Repeat(Time.unscaledTime, 7.5f) < 5f) label.text = fallback;
            KeepClearOfTheMenu();
        }

        /// <summary>
        /// The Menu button has the bottom right corner. On a phone held upright
        /// a long line reached under it, and the word that went missing was the
        /// last one of "Go and give him the perfect puzzle."
        ///
        /// So a line too long to sit beside the button sits above it.
        /// </summary>
        private void KeepClearOfTheMenu()
        {
            var line = label.rectTransform;
            float across = ((RectTransform)line.parent).rect.width;
            if (across <= 0f) return;

            const float Menu = 30f + 132f + 16f;       // its margin, its width, and some air
            bool tooLong = label.preferredWidth / 2f > across / 2f - Menu;
            line.anchoredPosition = new Vector2(0f, tooLong ? 104f : 48f);
            line.sizeDelta = new Vector2(Mathf.Min(900f, across - 48f), line.sizeDelta.y);
        }
    }
}
