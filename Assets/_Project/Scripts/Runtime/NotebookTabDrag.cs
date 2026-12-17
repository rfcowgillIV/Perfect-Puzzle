using UnityEngine;
using UnityEngine.EventSystems;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// Lets the notebook be dragged by its tab as well as by its page.
    ///
    /// The page is what carries the drag handler, which is fine while it is
    /// open and most of what is on screen. Shut, the page shrinks away to
    /// nothing and the tab is the only part left - so without this the
    /// notebook becomes undraggable at exactly the size where moving it
    /// matters most, which is on a phone.
    ///
    /// It forwards rather than duplicating: the same spine and the same
    /// clamping. It begins the drag through BeginDragFromTab rather than the
    /// ordinary entry point, because only a drag that started here is allowed
    /// to swallow the press that ends it - a drag of the page must leave the
    /// tab answering on the very next tap.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class NotebookTabDrag : MonoBehaviour, IDragHandler, IBeginDragHandler
    {
        [Tooltip("The notebook this tab belongs to.")]
        public NotebookPanel book;

        public void OnBeginDrag(PointerEventData e)
        {
            if (book != null) book.BeginDragFromTab(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (book != null) book.OnDrag(e);
        }
    }
}
