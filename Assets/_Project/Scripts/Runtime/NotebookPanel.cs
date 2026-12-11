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
    /// narrow screen it starts closed, with only its tab showing.
    ///
    /// Closing it is safe by construction: the notebook is a view of
    /// <see cref="Notebook"/>, never the record itself, and nothing about
    /// solving a case reads the panel. A player can close it and finish the
    /// game, which is the point - fairness rule 1 is enforced by
    /// CanAttemptSolution, not by whether the page happens to be visible.
    /// </summary>
    public class NotebookPanel : MonoBehaviour, IDragHandler, IBeginDragHandler
    {
        [Tooltip("The notebook panel. Defaults to the object this sits on.")]
        public RectTransform panel;

        [Tooltip("The tab that stays on screen when the notebook is closed.")]
        public RectTransform tab;

        [Tooltip("Label on the tab, so it can say which way it will move.")]
        public Text tabLabel;

        [Tooltip("The tab's button. Wired at runtime - a listener added by an "
                 + "editor script would not survive being saved to the scene.")]
        public Button tabButton;

        [Tooltip("How much of the notebook still shows when it is closed.")]
        public float peek = 34f;

        [Tooltip("Seconds for the open or close slide.")]
        public float slide = 0.18f;

        [Tooltip("Start closed when the notebook would cover more than this " +
                 "fraction of the screen's width.")]
        public float crowdedAt = 0.3f;

        public bool IsOpen { get; private set; } = true;

        private RectTransform _canvas;
        private Vector2 _openAt;
        private Vector2 _from, _to;
        private float _movingSince = -1f;
        private bool _dragged;

        private void Awake()
        {
            if (panel == null) panel = GetComponent<RectTransform>();
            _canvas = panel.parent as RectTransform;
            _openAt = panel.anchoredPosition;

            if (tabButton != null) tabButton.onClick.AddListener(TabPressed);
        }

        private void Start()
        {
            // Measured against the canvas rather than Screen.width: a phone
            // reports thousands of pixels and a scaled canvas reports its
            // reference width, and only the second one says whether the page
            // is actually covering the room.
            float across = _canvas != null ? _canvas.rect.width : 1920f;
            if (across > 1f && panel.rect.width / across > crowdedAt)
                SetOpen(false, animate: false);
            else
                Label();
        }

        private void Update()
        {
            Keyboard k = Keyboard.current;
            if (k != null && k.nKey.wasPressedThisFrame) Toggle();

            if (_movingSince < 0f) return;

            float t = (Time.unscaledTime - _movingSince) / Mathf.Max(0.01f, slide);
            if (t >= 1f)
            {
                panel.anchoredPosition = _to;
                _movingSince = -1f;
                return;
            }

            // Ease out, so it arrives like a hand letting go of it rather than
            // stopping dead.
            panel.anchoredPosition = Vector2.Lerp(_from, _to, 1f - (1f - t) * (1f - t));
        }

        public void Toggle() => SetOpen(!IsOpen);

        public void SetOpen(bool open, bool animate = true)
        {
            IsOpen = open;

            Vector2 target = open
                ? _openAt
                : new Vector2(_openAt.x - (panel.rect.width - peek), _openAt.y);

            if (animate && slide > 0f)
            {
                _from = panel.anchoredPosition;
                _to = target;
                _movingSince = Time.unscaledTime;
            }
            else
            {
                panel.anchoredPosition = target;
                _movingSince = -1f;
            }

            Label();
        }

        private void Label()
        {
            if (tabLabel == null) return;

            // The tab says what it will do, not what the panel currently is.
            // "Notebook" on a closed notebook reads as a title, and nobody
            // presses a title.
            tabLabel.text = IsOpen ? "Hide  <" : "Notebook  >";
        }

        public void OnBeginDrag(PointerEventData e)
        {
            _dragged = false;
        }

        public void OnDrag(PointerEventData e)
        {
            if (_canvas == null) return;

            // A drag cancels an in-flight slide, otherwise the panel fights the
            // hand that is holding it.
            _movingSince = -1f;
            _dragged = true;

            float scale = _canvas.lossyScale.x;
            if (scale <= 0f) scale = 1f;

            Vector2 at = panel.anchoredPosition + e.delta / scale;

            // Keep a corner of it reachable. A panel dragged entirely off the
            // screen is indistinguishable from one that was deleted.
            Rect c = _canvas.rect;
            at.x = Mathf.Clamp(at.x, -(panel.rect.width - peek), c.width - peek);
            at.y = Mathf.Clamp(at.y, -(c.height - peek), 0f);

            panel.anchoredPosition = at;

            // Where it was put is where "open" now means. Dragged while closed,
            // only the height carries over - the horizontal position is what
            // being closed is.
            if (IsOpen) _openAt = at;
            else _openAt.y = at.y;
        }

        /// <summary>
        /// For the tab's button: a drag that ends on the tab should move the
        /// notebook, not toggle it.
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
