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
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class CaptionBacking : MonoBehaviour
    {
        public Text caption;
        public float strength = 0.78f;

        private Image _image;

        private void Awake()
        {
            _image = GetComponent<Image>();
            Set(0f);
        }

        private void LateUpdate()
        {
            float want = caption != null && !string.IsNullOrEmpty(caption.text) ? strength : 0f;
            if (!Mathf.Approximately(_image.color.a, want))
                Set(Mathf.MoveTowards(_image.color.a, want, Time.unscaledDeltaTime * 5f));
        }

        private void Set(float alpha)
        {
            Color c = _image.color;
            c.a = alpha;
            _image.color = c;
        }
    }
}
