using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// The notebook as a thing the player owns rather than furniture bolted to
    /// the corner of the screen: it opens, it closes, and it can be dragged out
    /// of the way.
    ///
    /// This started as a small-screen fix. The panel is 430 points wide against
    /// a 1920 reference, which is fine on a desktop and eats a third of an
    /// iPhone, covering the room the player is meant to be searching. So on a
    /// narrow screen it starts closed, with only its spine and tab showing.
    ///
    /// Closing it is safe by construction: the notebook is a view of
    /// <see cref="Notebook"/>, never the record itself, and nothing about
    /// solving a case reads the panel. A player can close it and finish the
    /// game, which is the point - fairness rule 1 is enforced by
    /// CanAttemptSolution, not by whether the page happens to be visible.
    ///
    /// It closes by folding about its own spine rather than sliding off the
    /// edge, because it is a book and that is what books do. The page pivots on
    /// its left edge - already the panel's pivot, so the rotation needs no
    /// extra rig - and the tab rides along the page's visible edge as it
    /// swings, staying upright and tappable the whole way.
    /// </summary>
    public class NotebookPanel : MonoBehaviour, IDragHandler, IBeginDragHandler
    {
        /// <summary>How far the cover swings. Not 90: edge-on reads as deleted.</summary>
        private const float ShutAngle = -78f;

        [Tooltip("The notebook panel. Defaults to the object this sits on.")]
        public RectTransform panel;

        [Tooltip("The tab. A sibling of the panel, not a child, so it stays "
                 + "upright and readable while the page folds.")]
        public RectTransform tab;

        [Tooltip("Label on the tab, so it can say what pressing it will do.")]
        public Text tabLabel;

        [Tooltip("The tab's button. Wired at runtime - a listener added by an "
                 + "editor script would not survive being saved to the scene.")]
        public Button tabButton;

        [Tooltip("Gap between the page's visible edge and the tab.")]
        public float tabGap = 4f;

        [Tooltip("Seconds for the fold.")]
        public float fold = 0.26f;

        [Tooltip("Start closed when the notebook would cover more than this "
                 + "fraction of the screen's width.")]
        public float crowdedAt = 0.3f;

        [Tooltip("How faint the page goes while the detective is behind it.")]
        public float fadeTo = 0.3f;

        public bool IsOpen { get; private set; } = true;

        private RectTransform _canvas;
        private Vector2 _spineAt;

        // 1 is open, 0 is shut. Animating this rather than the angle keeps the
        // easing in one place, and lets a toggle mid-swing carry on from where
        // the page actually is instead of snapping.
        private float _t = 1f;
        private float _target = 1f;
        private bool _dragged;
        private bool _ready;

        private CanvasGroup _group;
        private Transform _player;
        private Camera _cam;

        private void Awake()
        {
            if (panel == null) panel = GetComponent<RectTransform>();
            _canvas = panel.parent as RectTransform;
            _spineAt = panel.anchoredPosition;

            if (tabButton != null) tabButton.onClick.AddListener(TabPressed);

            _group = panel.GetComponent<CanvasGroup>();
            if (_group == null) _group = panel.gameObject.AddComponent<CanvasGroup>();
        }

        private void Start()
        {
            // Measured against the canvas rather than Screen.width: a phone
            // reports thousands of pixels and a scaled canvas reports its
            // reference width, and only the second one says whether the page is
            // actually covering the room.
            float across = _canvas != null ? _canvas.rect.width : 1920f;
            bool crowded = across > 1f && panel.rect.width / across > crowdedAt;

            IsOpen = !crowded;
            _t = _target = IsOpen ? 1f : 0f;

            Apply();
            Label();

            var pc = FindFirstObjectByType<PlayerController>();
            if (pc != null) _player = pc.transform;
            _cam = Camera.main;

            // Nothing before this point is the player doing something, and the
            // notebook arriving already shut should not click at them.
            _ready = true;
        }

        private void Update()
        {
            Keyboard k = Keyboard.current;
            if (k != null && k.nKey.wasPressedThisFrame) Toggle();

            FadeForPlayer();

            if (Mathf.Approximately(_t, _target)) return;

            // Unscaled, so the notebook still works while the pause menu has
            // the game frozen.
            float step = Time.unscaledDeltaTime / Mathf.Max(0.01f, fold);
            _t = Mathf.MoveTowards(_t, _target, step);

            Apply();
        }

        /// <summary>
        /// The page is opaque and sits in the corner the detective walks
        /// through, so he disappears behind it. Rather than move the notebook
        /// or fence him out of the corner, the page goes faint while he is
        /// behind it - the way you would lift a book to see past it - and comes
        /// back the moment he steps clear.
        /// </summary>
        private void FadeForPlayer()
        {
            if (_group == null) return;

            float want = 1f;

            if (IsOpen && _player != null && _cam != null)
            {
                // His feet and roughly his hat: standing with only his head
                // behind the page still counts as hidden.
                if (Behind(_player.position) || Behind(_player.position + Vector3.up * 1.6f))
                    want = Mathf.Clamp01(fadeTo);
            }

            _group.alpha = Mathf.MoveTowards(_group.alpha, want, Time.unscaledDeltaTime * 4f);
        }

        private bool Behind(Vector3 world)
        {
            Vector3 screen = _cam.WorldToScreenPoint(world);
            if (screen.z <= 0f) return false;

            // The canvas is Screen Space Overlay, so the camera argument is
            // null here. Passing _cam would offset the point and the page would
            // fade at the wrong moments.
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(
                       panel, screen, null, out Vector2 local)
                   && panel.rect.Contains(local);
        }

        public void Toggle() => SetOpen(!IsOpen);

        public void SetOpen(bool open, bool animate = true)
        {
            IsOpen = open;
            _target = open ? 1f : 0f;

            if (!animate) _t = _target;

            Apply();
            Label();
        }

        private void Apply()
        {
            // Opening overshoots and settles, the way a book flops open past
            // where it means to sit. Closing accelerates into the shut
            // position, like a cover falling.
            float e = _target >= _t ? EaseOutBack(_t) : EaseInQuad(_t);

            float angle = Mathf.LerpUnclamped(ShutAngle, 0f, e);

            // The canvas is Screen Space Overlay, so a Y rotation squashes flat
            // with no perspective - true to the maths and a bit lifeless. A
            // couple of degrees of tilt and a touch of shrink as it folds give
            // it back the sense of a cover swinging away rather than a window
            // being closed.
            float shut = Mathf.Clamp01(1f - e);
            panel.localRotation = Quaternion.Euler(0f, angle, -3f * shut);
            panel.localScale = new Vector3(1f, 1f - 0.05f * shut, 1f);

            if (tab == null) return;

            // The page foreshortens as it swings, so the tab follows its
            // visible edge rather than sitting at a fixed offset. The cosine of
            // the fold angle is exactly how wide the page still looks.
            float showing = panel.rect.width * Mathf.Cos(angle * Mathf.Deg2Rad);
            tab.anchoredPosition = new Vector2(_spineAt.x + showing + tabGap,
                                               _spineAt.y - 16f);
        }

        private static float EaseInQuad(float t) => t * t;

        private static float EaseOutBack(float t)
        {
            const float c = 1.70158f;
            float u = t - 1f;
            return 1f + (c + 1f) * u * u * u + c * u * u;
        }

        private void Label()
        {
            if (tabLabel != null)
                // The tab says what it will do, not what the panel currently
                // is. "Notebook" on a closed notebook reads as a title, and
                // nobody presses a title.
                tabLabel.text = IsOpen ? "Hide  <" : "Notebook  >";

            if (_ready) AudioManager.Click();
        }

        public void OnBeginDrag(PointerEventData e)
        {
            _dragged = false;
        }

        public void OnDrag(PointerEventData e)
        {
            if (_canvas == null) return;

            _dragged = true;

            float scale = _canvas.lossyScale.x;
            if (scale <= 0f) scale = 1f;

            // The pivot is the page's top-left corner, which is also its spine,
            // so this moves the spine and the fold follows it.
            Vector2 at = _spineAt + e.delta / scale;

            // Keep a corner of it reachable. A panel dragged entirely off the
            // screen is indistinguishable from one that was deleted.
            Rect c = _canvas.rect;
            at.x = Mathf.Clamp(at.x, 0f, Mathf.Max(0f, c.width - 120f));
            at.y = Mathf.Clamp(at.y, -Mathf.Max(0f, c.height - 80f), 0f);

            _spineAt = at;
            panel.anchoredPosition = at;

            Apply();
        }

        /// <summary>
        /// For the tab's button: a drag that ends on the tab should have moved
        /// the notebook, not toggled it.
        /// </summary>
        public void TabPressed()
        {
            if (_dragged)
            {
                _dragged = false;
                return;
            }

            Toggle();
        }
    }
}
