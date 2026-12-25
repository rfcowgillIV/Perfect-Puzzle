using UnityEngine;
using UnityEngine.UI;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// The dark strip behind a caption: there while it has something to say.
    ///
    /// It used to be faint and permanent, which nobody could see in five dark
    /// rooms. Against the greenhouse's windows it was an empty grey bar across
    /// the top of the screen, and too pale to read white letters on.
    ///
    /// It also stands clear of the notebook. Drawn in the middle of the screen
    /// it had room on a wide one, but an iPad is squarer, and there the open
    /// notebook's tab sat on top of the first few letters of every long line,
    /// which is where the name of whoever is speaking goes.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class CaptionBacking : MonoBehaviour
    {
        public Text caption;
        public float strength = 0.78f;

        private const float Gap = 12f;

        // Any narrower than this and a line is a column. Better where it was.
        private const float Narrowest = 560f;

        private static readonly Vector3[] Corners = new Vector3[4];

        private Image _image;
        private RectTransform _rect, _over;
        private Vector2 _drawn;
        private float _drawnX;
        private NotebookPanel _book;
        private RectTransform _hint;

        private void Awake()
        {
            _image = GetComponent<Image>();
            _rect = GetComponent<RectTransform>();
            _drawn = _rect.sizeDelta;
            _drawnX = _rect.anchoredPosition.x;
            Set(0f);
        }

        private void Start()
        {
            _book = FindFirstObjectByType<NotebookPanel>();
            var runner = FindFirstObjectByType<CaseRunner>();
            if (runner != null && runner.hintPanel != null) _hint = runner.hintPanel.transform as RectTransform;
        }

        private void LateUpdate()
        {
            float want = caption != null && !string.IsNullOrEmpty(caption.text) ? strength : 0f;
            if (!Mathf.Approximately(_image.color.a, want))
                Set(Mathf.MoveTowards(_image.color.a, want, Time.unscaledDeltaTime * 5f));
            StandClear();
        }

        /// <summary>
        /// Into whatever room there is between the notebook and the hints.
        /// Across first, and narrower only if across wasn't enough.
        /// </summary>
        private void StandClear()
        {
            _over = _rect.parent as RectTransform;
            if (_over == null || !Mathf.Approximately(_rect.anchorMin.x, _rect.anchorMax.x)) return;

            Rect all = _over.rect;
            float middle = Mathf.Lerp(all.xMin, all.xMax, _rect.anchorMin.x) + _drawnX;
            float top = Mathf.Lerp(all.yMin, all.yMax, _rect.anchorMin.y) + _rect.anchoredPosition.y + (1f - _rect.pivot.y) * _drawn.y;
            float foot = top - _drawn.y, half = _drawn.x * 0.5f;
            float from = all.xMin + Gap, to = all.xMax - Gap;

            if (_book != null)
            {
                Keep(_book.tab, middle, foot, top, ref from, ref to);
                if (_book.IsOpen) Keep(_book.panel, middle, foot, top, ref from, ref to);
            }
            Keep(_hint, middle, foot, top, ref from, ref to);

            float wide = _drawn.x, x = middle;
            if (to - from >= Narrowest && (from > middle - half || to < middle + half))
            {
                wide = Mathf.Min(_drawn.x, to - from);
                x = Mathf.Clamp(middle, from + wide * 0.5f, to - wide * 0.5f);
            }

            var size = new Vector2(wide, _drawn.y);
            var at = new Vector2(_drawnX + x - middle, _rect.anchoredPosition.y);
            if ((_rect.sizeDelta - size).sqrMagnitude > 0.01f) _rect.sizeDelta = size;
            if ((_rect.anchoredPosition - at).sqrMagnitude > 0.01f) _rect.anchoredPosition = at;
        }

        /// <summary>Brings one end in, if this is level with the caption.</summary>
        private void Keep(RectTransform thing, float middle, float foot, float top, ref float from, ref float to)
        {
            if (thing == null || !thing.gameObject.activeInHierarchy) return;
            thing.GetWorldCorners(Corners);
            Vector2 a = _over.InverseTransformPoint(Corners[0]), b = a;
            for (int i = 1; i < 4; i++)
            {
                Vector2 c = _over.InverseTransformPoint(Corners[i]);
                a = Vector2.Min(a, c);
                b = Vector2.Max(b, c);
            }
            if (b.y <= foot || a.y >= top || b.x - a.x < 1f) return;
            if ((a.x + b.x) * 0.5f < middle) from = Mathf.Max(from, b.x + Gap);
            else to = Mathf.Min(to, a.x - Gap);
        }

        private void Set(float alpha)
        {
            Color c = _image.color;
            c.a = alpha;
            _image.color = c;
        }
    }
}
