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

        // Any narrower than this and a line is a column.
        private const float Narrowest = 460f;

        private static readonly Vector3[] Corners = new Vector3[4];

        private Image _image;
        private RectTransform _rect, _over;
        private Vector2 _drawn, _drawnAt;
        private NotebookPanel _book;
        private RectTransform _hint;

        private void Awake()
        {
            _image = GetComponent<Image>();
            _rect = GetComponent<RectTransform>();
            _drawn = _rect.sizeDelta;
            _drawnAt = _rect.anchoredPosition;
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
        /// Across first, and narrower only if across wasn't enough. A phone
        /// held upright hasn't the width for the hints as well, and there it
        /// goes underneath them. Off the edge of the screen is never a choice.
        /// </summary>
        private void StandClear()
        {
            _over = _rect.parent as RectTransform;
            if (_over == null || !Mathf.Approximately(_rect.anchorMin.x, _rect.anchorMax.x)) return;

            Rect all = _over.rect;
            float middle = Mathf.Lerp(all.xMin, all.xMax, _rect.anchorMin.x) + _drawnAt.x;
            float top = Mathf.Lerp(all.yMin, all.yMax, _rect.anchorMin.y) + _drawnAt.y, foot = top - _drawn.y;
            float from = all.xMin + Gap, to = all.xMax - Gap, down = 0f;

            if (_book != null)
            {
                Keep(_book.tab, middle, foot, top, ref from, ref to);
                if (_book.IsOpen) Keep(_book.panel, middle, foot, top, ref from, ref to);
            }
            if (!Keep(_hint, middle, foot, top, ref from, ref to)) down = top - Lowest(_hint) + Gap;

            float wide = Mathf.Min(_drawn.x, to - from);
            float across = Mathf.Clamp(middle, from + wide * 0.5f, to - wide * 0.5f) - middle;
            Move(wide, _rect.sizeDelta.y, across, down);

            // Two lines fit the strip as drawn. A third and a fourth make it
            // taller, downward: they used to go off the top of a phone.
            float need = caption != null && caption.text.Length > 0 ? caption.preferredHeight : 0f;
            Move(wide, need > _drawn.y + 4f ? need + Gap : _drawn.y, across, down);
        }

        private void Move(float wide, float tall, float across, float down)
        {
            Vector2 size = new Vector2(wide, tall), at = _drawnAt + new Vector2(across, -down);
            if ((_rect.sizeDelta - size).sqrMagnitude > 0.01f) _rect.sizeDelta = size;
            if ((_rect.anchoredPosition - at).sqrMagnitude > 0.01f) _rect.anchoredPosition = at;
        }

        /// <summary>Brings one end in, if this is level with the caption. False if there wasn't the room to.</summary>
        private bool Keep(RectTransform thing, float middle, float foot, float top, ref float from, ref float to)
        {
            if (thing == null || !thing.gameObject.activeInHierarchy) return true;
            Extent(thing, out Vector2 a, out Vector2 b);
            if (b.y <= foot || a.y >= top || b.x - a.x < 1f) return true;

            float left = from, right = to;
            if ((a.x + b.x) * 0.5f < middle) left = Mathf.Max(from, b.x + Gap);
            else right = Mathf.Min(to, a.x - Gap);
            if (right - left < Narrowest) return false;
            from = left;
            to = right;
            return true;
        }

        private float Lowest(RectTransform thing)
        {
            Extent(thing, out Vector2 a, out _);
            return a.y;
        }

        private void Extent(RectTransform thing, out Vector2 a, out Vector2 b)
        {
            thing.GetWorldCorners(Corners);
            a = b = _over.InverseTransformPoint(Corners[0]);
            for (int i = 1; i < 4; i++)
            {
                Vector2 c = _over.InverseTransformPoint(Corners[i]);
                a = Vector2.Min(a, c);
                b = Vector2.Max(b, c);
            }
        }

        private void Set(float alpha)
        {
            Color c = _image.color;
            c.a = alpha;
            _image.color = c;
        }
    }
}
