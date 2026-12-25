using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PerfectPuzzle.Runtime
{
    /// <summary>A finger on a picture, as how far across it the finger is.</summary>
    public class GallerySlide : MonoBehaviour, IPointerDownHandler, IDragHandler, IPadTarget
    {
        public RectTransform across;
        public Action<float> Moved;

        private float _at = 0.5f;

        // On a controller it is picked like a button, and then left and right are the finger.
        private void OnEnable() { _at = 0.5f; PadFocus.Others.Add(this); }
        private void OnDisable() => PadFocus.Others.Remove(this);
        public bool Ready => isActiveAndEnabled;
        public RectTransform Rect => (RectTransform)transform;
        public void Press() { }
        public bool Nudge(float by) { _at = Mathf.Clamp01(_at + by * 0.75f); Moved?.Invoke(_at); return true; }

        public void OnPointerDown(PointerEventData e) => Tell(e);
        public void OnDrag(PointerEventData e) => Tell(e);

        private void Tell(PointerEventData e)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(across, e.position, e.pressEventCamera, out Vector2 at)) return;
            Rect r = across.rect;
            Moved?.Invoke(_at = Mathf.Clamp01((at.x - r.xMin) / r.width));
        }
    }
}
