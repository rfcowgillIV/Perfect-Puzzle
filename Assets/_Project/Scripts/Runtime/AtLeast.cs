using UnityEngine;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// For a page that needs so much room and no less. Given less than that it
    /// is laid out as if it had it, and then the whole page is drawn smaller.
    ///
    /// Bigger letters on a phone held sideways left the desk with more to say
    /// than it had height to say it in, and the cards went under the buttons.
    /// Whatever fits is the biggest it can be.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class AtLeast : MonoBehaviour
    {
        public float wide, high;

        private void OnEnable() => LateUpdate();

        private void LateUpdate()
        {
            var me = (RectTransform)transform;
            Vector2 room = ((RectTransform)me.parent).rect.size;
            if (room.x < 1f || room.y < 1f) return;
            float size = Mathf.Min(1f, room.x / wide, room.y / high);
            Vector2 more = room * (1f / size - 1f);
            if ((me.sizeDelta - more).sqrMagnitude < 0.01f) return;
            me.localScale = new Vector3(size, size, 1f);
            me.sizeDelta = more;
        }
    }
}
