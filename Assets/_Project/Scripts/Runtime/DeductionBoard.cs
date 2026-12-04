using System;
using System.Collections.Generic;
using System.Linq;
using PerfectPuzzle.Cases;
using UnityEngine;
using UnityEngine.UI;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// The accusation board: every suspect, what is known about each, and the
    /// chance to name one.
    ///
    /// Each suspect's facts stay on screen next to their name rather than hiding
    /// behind a click. The puzzle is holding three descriptions against five
    /// clues at once, and making the player re-open cards to compare them is
    /// memory work, not deduction.
    ///
    /// A wrong accusation is never a dead end. Deduction.Accuse returns the
    /// authored line naming the clue that clears that suspect, the card is struck
    /// out, and the rest stay live - so a wrong guess teaches the player
    /// something and narrows the case, exactly as crossing a name off would.
    /// </summary>
    public class DeductionBoard : MonoBehaviour
    {
        [Header("Text")]
        public Text feedbackText;

        [Header("Suspects")]
        public Button[] suspectButtons;
        public Text[] suspectLabels;

        /// <summary>Raised when the right suspect is named.</summary>
        public event Action Solved;

        /// <summary>Raised on a wrong accusation, carrying the rebuttal.</summary>
        public event Action<string> Rejected;

        private CaseDefinition _case;
        private DeductionPuzzle _puzzle;
        private readonly List<string> _cleared = new List<string>();
        private bool _solved;

        private static readonly Color Live = new Color(0.22f, 0.25f, 0.34f);
        private static readonly Color Cleared = new Color(0.16f, 0.17f, 0.20f);

        private void Awake()
        {
            for (int i = 0; i < suspectButtons.Length; i++)
            {
                int index = i;
                suspectButtons[i].onClick.AddListener(() => Accuse(index));
            }

            // Not SetActive(false) here - see the same note on ArrangementBoard.
            // The scene saves this active so Awake runs and these listeners hook;
            // the runner hides it in Start.
        }

        public void Show(CaseDefinition caseDefinition, DeductionPuzzle puzzle)
        {
            if (puzzle == null || puzzle.suspects == null || puzzle.suspects.Length == 0)
            {
                Debug.LogError("DeductionBoard: asked to show a puzzle with no suspects.");
                return;
            }

            _case = caseDefinition;
            _puzzle = puzzle;
            _solved = false;
            _cleared.Clear();

            if (feedbackText != null)
                feedbackText.text = "Name the one your clues cannot rule out.";

            gameObject.SetActive(true);
            Redraw();
        }

        private void Redraw()
        {
            for (int i = 0; i < suspectButtons.Length; i++)
            {
                bool used = _puzzle != null && i < _puzzle.suspects.Length &&
                            _puzzle.suspects[i] != null;
                suspectButtons[i].gameObject.SetActive(used);
                if (!used) continue;

                Suspect suspect = _puzzle.suspects[i];
                bool cleared = _cleared.Contains(suspect.suspectId);

                suspectButtons[i].image.color = cleared ? Cleared : Live;
                suspectButtons[i].interactable = !cleared && !_solved;

                // No <s> tag: legacy UnityEngine.UI.Text has no strikethrough and
                // would print the markup. Say it in words instead.
                string name = cleared
                    ? $"{suspect.displayName}   - ruled out"
                    : suspect.displayName;
                suspectLabels[i].text = $"{name}\n{suspect.facts}";
                suspectLabels[i].color = cleared
                    ? new Color(0.45f, 0.46f, 0.50f)
                    : new Color(0.95f, 0.93f, 0.88f);
            }
        }

        private void Accuse(int index)
        {
            if (_solved || _puzzle == null || index >= _puzzle.suspects.Length) return;

            Suspect suspect = _puzzle.suspects[index];
            if (suspect == null || _cleared.Contains(suspect.suspectId)) return;

            AccusationResult result = Deduction.Accuse(_case, _puzzle, suspect.suspectId);

            if (result.Correct)
            {
                _solved = true;
                if (feedbackText != null) feedbackText.text = string.Empty;
                Redraw();
                Solved?.Invoke();
                return;
            }

            AudioManager.Wrong();
            _cleared.Add(suspect.suspectId);
            if (feedbackText != null) feedbackText.text = result.Explanation;
            Redraw();
            Rejected?.Invoke(result.Explanation);
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
