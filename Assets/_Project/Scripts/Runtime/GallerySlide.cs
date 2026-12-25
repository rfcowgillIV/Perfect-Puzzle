using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PerfectPuzzle.Runtime
{
    /// <summary>A finger on a picture, as how far across it the finger is.</summary>
    public class GallerySlide : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        public RectTransform across;
        public Action<float> Moved;

        public void OnPointerDown(PointerEventData e) => Tell(e);
        public void OnDrag(PointerEventData e) => Tell(e);

        private void Tell(PointerEventData e)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(across, e.position, e.pressEventCamera, out Vector2 at)) return;
            Rect r = across.rect;
            Moved?.Invoke(Mathf.Clamp01((at.x - r.xMin) / r.width));
        }
    }
}
