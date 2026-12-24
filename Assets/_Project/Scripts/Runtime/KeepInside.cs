using UnityEngine;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// Keeps a group of words on a screen shorter than the one they were laid
    /// out on.
    ///
    /// The title and the last card are placed by distance from the middle, for
    /// a canvas 1080 units tall. A phone on its side gives 600 to 740, so
    /// everything past the edge of that was simply not there: the start button
    /// on one screen, and "Merry Christmas 2026" on the other.
    ///
    /// It shrinks the group a little and then slides it, all together, so the
    /// spacing inside it survives. On a screen tall enough it does nothing.
    /// </summary>
    public class KeepInside : MonoBehaviour
    {
        [Tooltip("How far the contents reach above the middle, in canvas units.")]
        public float above;

        [Tooltip("How far they reach below it.")]
        public float below;

        [Tooltip("How far to either side, for one wide enough to need it. Nought is no matter.")]
        public float across;

        [Tooltip("The most it may shrink before it starts sliding instead.")]
        public float smallest = 0.78f;

        private const float Margin = 12f;

        private RectTransform _rect;
        private Vector2 _drawnAt;

        private void Awake()
        {
            _rect = (RectTransform)transform;
            _drawnAt = _rect.anchoredPosition;
        }

        private void LateUpdate()
        {
            float half = ((RectTransform)_rect.parent).rect.height / 2f - Margin;
            float reach = Mathf.Max(above, below);
            if (half <= 0f || reach <= 0f) return;

            float size = Mathf.Clamp(half / reach, smallest, 1f);
            if (across > 0f) size = Mathf.Min(size, (((RectTransform)_rect.parent).rect.width / 2f - Margin) / across);
            float slide = Mathf.Max(0f, below * size - half) - Mathf.Max(0f, above * size - half);

            _rect.localScale = new Vector3(size, size, 1f);
            _rect.anchoredPosition = _drawnAt + new Vector2(0f, slide);
        }
    }
}
