using UnityEngine;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// Keeps the room in frame on a screen that is not the shape it was built for.
    ///
    /// Both of Unity's camera sizes are VERTICAL: fieldOfView is the vertical
    /// angle, orthographicSize is half the vertical extent. The horizontal view
    /// is whatever the aspect ratio leaves over. So a camera framed in a
    /// landscape window shows less and less of the room's WIDTH as the window
    /// narrows, and on a phone held upright that means a tall slice of room
    /// with the clues off either side. The game looks fine and is unplayable.
    ///
    /// The title screen fails the same way inside out: its sprites keep their
    /// world size while the visible width collapses, so they swell until the
    /// detective's face covers a third of the screen.
    ///
    /// So below the shape it was framed for, the vertical size opens up far
    /// enough to hold the horizontal view still. Above it, nothing happens, and
    /// the landscape framing everyone has been looking at is untouched.
    ///
    /// The orthographic case is exact. The perspective one is capped, because
    /// holding the full width at a phone's portrait ratio needs an angle so
    /// wide the room bends at the edges - a worse picture than a slightly
    /// narrow one. Upright on a phone is a rescue, not the way to play.
    /// </summary>
    // Deliberately not [ExecuteAlways]: the scenes are generated in batch
    // mode, where the window has no meaningful shape, and a value worked out
    // there would be saved into the scene for no reason. It corrects itself on
    // the first frame of play either way.
    [RequireComponent(typeof(Camera))]
    public class CameraFraming : MonoBehaviour
    {
        [Tooltip("The window shape everything was framed in. Wider than this changes nothing.")]
        public float designAspect = 16f / 9f;

        [Tooltip("Vertical field of view at the design shape, for a perspective camera.")]
        public float designFieldOfView = 34f;

        [Tooltip("Half the vertical extent at the design shape, for an orthographic camera.")]
        public float designOrthographicSize = 3.2f;

        [Tooltip("As wide as the angle is allowed to open. Past this the room bends.")]
        public float widestFieldOfView = 70f;

        private Camera _camera;
        private float _lastAspect = -1f;

        private void Awake() => _camera = GetComponent<Camera>();

        // LateUpdate rather than Awake: the aspect is not known until there is
        // a window, and it changes again when a phone is turned over.
        private void LateUpdate()
        {
            if (_camera == null) _camera = GetComponent<Camera>();
            if (_camera == null) return;

            float aspect = _camera.aspect;
            if (aspect <= 0f || Mathf.Approximately(aspect, _lastAspect)) return;
            _lastAspect = aspect;

            // How much narrower than designed, as a fraction. 1 means the same
            // shape or wider, and nothing below needs doing.
            float narrowness = Mathf.Min(1f, aspect / designAspect);

            if (_camera.orthographic)
            {
                _camera.orthographicSize = designOrthographicSize / narrowness;
                return;
            }

            if (narrowness >= 1f)
            {
                _camera.fieldOfView = designFieldOfView;
                return;
            }

            float halfVertical = Mathf.Tan(designFieldOfView * 0.5f * Mathf.Deg2Rad);
            float wanted = 2f * Mathf.Atan(halfVertical / narrowness) * Mathf.Rad2Deg;

            _camera.fieldOfView = Mathf.Min(wanted, widestFieldOfView);
        }
    }
}
