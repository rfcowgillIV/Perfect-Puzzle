using UnityEngine;
using UnityEngine.EventSystems;

namespace PerfectPuzzle.Runtime
{
    /// <summary>One loose piece. It follows the finger, and then it asks the board where that was.</summary>
    public class JigsawPiece : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler, IPadTarget
    {
        public int column, row;
        [HideInInspector] public Jigsaw owner;

        public bool Fixed { get; private set; }
        public bool Moved { get; private set; }
        public RectTransform Rect => (RectTransform)transform;

        private Vector2 _grip;

        // ---- on a controller: pick it, press A, push it about, press A again
        private void OnEnable() => PadFocus.Others.Add(this);
        private void OnDisable() => PadFocus.Others.Remove(this);
        public bool Ready => !Fixed && owner != null && owner.Open;
        public void Press() => owner.Carry(this);
        public bool Nudge(float by) => false;

        /// <summary>Off the tray and up to size, wherever it is.</summary>
        public void Lift()
        {
            Rect.SetAsLastSibling();
            Rect.localScale = Vector3.one * 1.06f;
            Moved = true;
        }

        public void Deal(Vector2 at, float size, bool leaveIt)
        {
            if (Fixed || leaveIt) return;
            Rect.anchoredPosition = at;
            Rect.localScale = Vector3.one * size;
        }

        public void Fix(Vector2 home)
        {
            Fixed = true;
            Rect.anchoredPosition = home;
            Rect.localScale = Vector3.one;
            Rect.SetAsFirstSibling();      // under anything still being carried about
        }

        private bool Under(PointerEventData e, out Vector2 at) =>
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)Rect.parent, e.position, e.pressEventCamera, out at);

        public void OnPointerDown(PointerEventData e)
        {
            if (Fixed || !Under(e, out Vector2 at)) return;
            // It grows as it is picked up, and the bit of picture he has hold of stays under his finger.
            _grip = (Rect.anchoredPosition - at) * (1.06f / Mathf.Max(0.1f, Rect.localScale.x));
            Rect.SetAsLastSibling();
            Rect.localScale = Vector3.one * 1.06f;
            Moved = true;
            Rect.anchoredPosition = at + _grip;
        }

        public void OnDrag(PointerEventData e)
        {
            if (Fixed || !Under(e, out Vector2 at)) return;
            Rect.anchoredPosition = at + _grip;
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (Fixed) return;
            Rect.localScale = Vector3.one;
            owner.Dropped(this);
        }
    }
}
