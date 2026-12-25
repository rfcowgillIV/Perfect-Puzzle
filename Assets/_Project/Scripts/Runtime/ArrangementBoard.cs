using System;
using System.Collections.Generic;
using System.Linq;
using PerfectPuzzle.Cases;
using UnityEngine;
using UnityEngine.UI;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// The row of tiles the player reorders to solve an arrangement puzzle.
    ///
    /// Interaction is click-a-tile, click-another-tile, they swap. Dragging would
    /// feel more tactile, but swapping cannot produce an invalid board state, has
    /// no failure mode on a trackpad, and is the same number of actions. The
    /// puzzle is the constraints, not the mouse handling.
    ///
    /// Correctness is decided by the constraints, never by comparing against the
    /// authored solution. The validator already proves exactly one arrangement
    /// satisfies them, so checking the rules is equivalent - and it means a player
    /// who finds a legitimate route the author did not picture is still right.
    /// </summary>
    public class ArrangementBoard : MonoBehaviour
    {
        [Header("Text")]
        public Text rulesText;
        public Text feedbackText;

        [Header("Tiles")]
        public Button[] tileButtons;
        public Text[] tileLabels;

        [Header("Controls")]
        public Button checkButton;

        /// <summary>Raised once the board satisfies every constraint.</summary>
        public event Action Solved;

        /// <summary>
        /// Raised on a failed check, carrying the rule that was broken. Fairness
        /// rule 4 again: an attempt is never answered with a bare "no".
        /// </summary>
        public event Action<ArrangementConstraint> Rejected;

        private ArrangementPuzzle _puzzle;

        /// <summary>
        /// The constraints, never null. Validate() rejects a puzzle with none, but
        /// the board is also opened on half-authored data while a case is being
        /// written, and throwing there hides the real problem behind a stack trace.
        /// </summary>
        private IEnumerable<ArrangementConstraint> Rules =>
            _puzzle?.constraints?.Where(c => c != null) ?? Enumerable.Empty<ArrangementConstraint>();
        private readonly List<string> _order = new List<string>();
        private int _selected = -1;
        private bool _solved;

        /// <summary>
        /// Tiles in this game are named after their colour, so the board shows the
        /// colour rather than making the player read four words. Anything not in
        /// this table falls back to slate and relies on its label.
        /// </summary>
        private static readonly Dictionary<string, Color> Swatches =
            new Dictionary<string, Color>(StringComparer.OrdinalIgnoreCase)
            {
                ["green"]  = new Color(0.36f, 0.62f, 0.33f),
                ["red"]    = new Color(0.75f, 0.27f, 0.24f),
                ["yellow"] = new Color(0.85f, 0.71f, 0.26f),
                ["blue"]   = new Color(0.27f, 0.44f, 0.72f),
                ["purple"] = new Color(0.47f, 0.34f, 0.65f),
                ["orange"] = new Color(0.83f, 0.50f, 0.22f),
                ["white"]  = new Color(0.88f, 0.87f, 0.84f),
                ["black"]  = new Color(0.17f, 0.16f, 0.18f),
            };

        private static readonly Color Slate = new Color(0.42f, 0.44f, 0.50f);

        private void Awake()
        {
            for (int i = 0; i < tileButtons.Length; i++)
            {
                int index = i;
                tileButtons[i].onClick.AddListener(() => OnTileClicked(index));
            }

            if (checkButton != null) checkButton.onClick.AddListener(Check);

            // Deliberately NOT SetActive(false) here. The scene saves this object
            // active so Awake runs during load and these listeners get hooked; the
            // runner hides it in Start. Disabling it here instead would mean that
            // a board saved inactive hooks its listeners and then switches itself
            // off again the first time anything tried to show it.
        }

        public void Show(ArrangementPuzzle puzzle)
        {
            if (puzzle == null || puzzle.items == null || puzzle.items.Length == 0)
            {
                Debug.LogError("ArrangementBoard: asked to show a puzzle with no items.");
                return;
            }

            _puzzle = puzzle;
            _solved = false;
            _selected = -1;

            _order.Clear();
            _order.AddRange(StartingOrder(puzzle));

            if (rulesText != null)
            {
                IEnumerable<string> lines = Rules
                    .Where(c => !string.IsNullOrWhiteSpace(c.playerFacing))
                    .Select(c => $"-  {c.playerFacing}");
                rulesText.text = string.Join("\n", lines);
            }

            if (feedbackText != null)
                feedbackText.text = "Click two tiles to swap them, then check your answer.";

            if (checkButton != null) checkButton.interactable = true;

            gameObject.SetActive(true);
            Redraw();
        }

        /// <summary>
        /// A deliberately wrong opening board, chosen the same way every run so the
        /// scene is reproducible and a screenshot means something. Reversed first,
        /// then rotated if the reverse happens to be legal - the player should
        /// never open the puzzle already solved.
        /// </summary>
        private static List<string> StartingOrder(ArrangementPuzzle puzzle)
        {
            var candidates = new List<List<string>>();

            var reversed = puzzle.items.Reverse().ToList();
            candidates.Add(reversed);

            for (int shift = 1; shift < puzzle.items.Length; shift++)
                candidates.Add(puzzle.items.Skip(shift).Concat(puzzle.items.Take(shift)).ToList());

            foreach (List<string> candidate in candidates)
                if (!Satisfies(puzzle, candidate))
                    return candidate;

            // Every rotation is legal, so the puzzle is not actually constrained.
            // Validate() would already have complained; start somewhere anyway.
            return reversed;
        }

        private static bool Satisfies(ArrangementPuzzle puzzle, IList<string> order) =>
            (puzzle.constraints ?? Array.Empty<ArrangementConstraint>())
                .Where(c => c != null).All(c => c.IsSatisfiedBy(order));

        private void OnTileClicked(int index)
        {
            if (_solved || index >= _order.Count) return;

            if (_selected < 0)
            {
                _selected = index;
                AudioManager.Click();
            }
            else if (_selected == index)
            {
                _selected = -1;           // clicking the held tile puts it back down
                AudioManager.Click();
            }
            else
            {
                (_order[_selected], _order[index]) = (_order[index], _order[_selected]);
                AudioManager.Swap();
                _selected = -1;
                if (feedbackText != null) feedbackText.text = string.Empty;
            }

            Redraw();
        }

        private void Redraw()
        {
            for (int i = 0; i < tileButtons.Length; i++)
            {
                bool used = i < _order.Count;
                tileButtons[i].gameObject.SetActive(used);
                if (!used) continue;

                string item = _order[i];
                Color swatch = Swatches.TryGetValue(item, out Color c) ? c : Slate;

                // The held tile is lifted: brighter, and bracketed in the label so
                // the selection is legible even where the colour shift is not.
                bool held = i == _selected;
                tileButtons[i].image.color = held ? Brighten(swatch) : swatch;
                tileLabels[i].color = InkOn(held ? Brighten(swatch) : swatch);
                tileLabels[i].text = held ? $"[ {item} ]" : item;
                tileLabels[i].fontStyle = held ? FontStyle.Bold : FontStyle.Normal;
            }
        }

        private static readonly Color DarkInk = new Color(0.08f, 0.06f, 0.10f), LightInk = new Color(0.98f, 0.96f, 0.92f);

        /// <summary>
        /// Whichever ink shows up better on it. The name is all there is to go
        /// by for somebody who can't tell the red one from the green one, and
        /// on the yellow it was pale on pale.
        /// </summary>
        private static Color InkOn(Color c)
        {
            float Linear(float v) => v <= 0.04045f ? v / 12.92f : Mathf.Pow((v + 0.055f) / 1.055f, 2.4f);
            float light = 0.2126f * Linear(c.r) + 0.7152f * Linear(c.g) + 0.0722f * Linear(c.b);
            return (light + 0.05f) / 0.053f > 1.0f / (light + 0.05f) ? DarkInk : LightInk;
        }

        private static Color Brighten(Color c) =>
            new Color(Mathf.Min(1f, c.r + 0.28f), Mathf.Min(1f, c.g + 0.28f),
                      Mathf.Min(1f, c.b + 0.28f));

        public void Check()
        {
            if (_solved || _puzzle == null) return;

            ArrangementConstraint broken = Rules.FirstOrDefault(c => !c.IsSatisfiedBy(_order));

            if (broken == null)
            {
                _solved = true;
                _selected = -1;
                // Hidden rather than just disabled: a greyed-out button next to a
                // finished puzzle reads as something you failed to press.
                if (checkButton != null) checkButton.gameObject.SetActive(false);
                if (feedbackText != null) feedbackText.text = string.Empty;
                Redraw();
                Solved?.Invoke();
                return;
            }

            AudioManager.Wrong();
            if (feedbackText != null) feedbackText.text = $"Not yet - {broken.playerFacing}";
            Rejected?.Invoke(broken);
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
