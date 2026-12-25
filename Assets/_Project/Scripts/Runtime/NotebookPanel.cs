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

        /// How far a finger may wander before it is a drag and not a press.
        private const float DragSlop = 8f;

        /// <summary>How much the aspect ratio must move to count as a reshape.</summary>
        private const float ReshapeBy = 0.15f;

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

        [Tooltip("The little notebook drawn on the tab, shown once it is shut.")]
        public RectTransform tabIcon;

        [Tooltip("The tab's size with a word on it.")]
        public Vector2 tabOpenSize = new Vector2(150f, 44f);

        [Tooltip("The tab's size once it is just an icon.")]
        public Vector2 tabShutSize = new Vector2(56f, 56f);

        [Tooltip("Seconds for the fold.")]
        public float fold = 0.26f;

        [Tooltip("Start closed when the notebook would cover more than this "
                 + "fraction of the screen's width.")]
        public float crowdedAt = 0.3f;

        [Tooltip("How faint the page goes while the detective is behind it.")]
        public float fadeTo = 0.3f;

        [Tooltip("Start closed when the notebook would cover more than this "
                 + "fraction of the screen's height.")]
        public float tallAt = 0.55f;

        public bool IsOpen { get; private set; } = true;

        private RectTransform _canvas;
        private Vector2 _spineAt;

        // 1 is open, 0 is shut. Animating this rather than the angle keeps the
        // easing in one place, and lets a toggle mid-swing carry on from where
        // the page actually is instead of snapping.
        private float _t = 1f;
        private float _target = 1f;
        private bool _dragged;
        private float _dragMoved;
        private bool _dragFromTab;
        private bool _tabOnLeft;
        private bool _ready;

        private CanvasGroup _group;
        private CanvasGroup _iconGroup;
        private Vector2 _lastCanvasSize = Vector2.zero;
        private Transform _player;
        private Camera _cam;

        private void Awake()
        {
            if (panel == null) panel = GetComponent<RectTransform>();
            _canvas = panel.parent as RectTransform;
            _spineAt = panel.anchoredPosition;

            if (tabButton != null) tabButton.onClick.AddListener(TabPressed);

            if (tabIcon != null)
            {
                _iconGroup = tabIcon.GetComponent<CanvasGroup>();
                if (_iconGroup == null) _iconGroup = tabIcon.gameObject.AddComponent<CanvasGroup>();
                _iconGroup.blocksRaycasts = false;   // the tab takes the press
            }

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
            float down = _canvas != null ? _canvas.rect.height : 1080f;

            // Height counts as much as width. A phone turned sideways is about
            // four hundred pixels tall, and a page that leaves a sliver of room
            // above and below it is covering the game just as surely as a wide
            // one is - it simply does it in the other direction.
            bool crowded = (across > 1f && panel.rect.width / across > crowdedAt)
                           || (down > 1f && panel.rect.height / down > tallAt);

            IsOpen = !crowded;
            _t = _target = IsOpen ? 1f : 0f;

            KeepOnScreen();
            Apply();
            Label();
            KeepTabInFront();

            // Recorded here, not left at zero. Update treats a change in this
            // as the screen having been turned over, and a zero start meant
            // the very first frame always counted as a change - harmless while
            // that only re-clamped the page, and not harmless at all now that
            // it folds the notebook away.
            if (_canvas != null) _lastCanvasSize = _canvas.rect.size;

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
            if ((k != null && k.nKey.wasPressedThisFrame) || Pad.Notebook) Toggle();

            FadeForPlayer();

            // Cheap, and the only way to notice a phone being turned over.
            if (_canvas != null && _canvas.rect.size != _lastCanvasSize)
            {
                Vector2 was = _lastCanvasSize;
                _lastCanvasSize = _canvas.rect.size;
                ScreenChanged(was);
            }

            if (Mathf.Approximately(_t, _target)) return;

            // Unscaled, so the notebook still works while the pause menu has
            // the game frozen.
            float step = Time.unscaledDeltaTime / Mathf.Max(0.01f, fold);
            _t = Mathf.MoveTowards(_t, _target, step);

            Apply();
        }

        /// <summary>
        /// The phone was turned over, or a foldable was opened.
        ///
        /// Clamping the page back onto the new screen was not enough. A
        /// notebook left open across the middle of a freshly rotated screen is
        /// in the way wherever it was, because the spot it was put in was
        /// chosen against a screen of the other shape - and the player has to
        /// find it and move it before they can see the room again.
        ///
        /// So it folds itself away and goes to a corner. Shut, it is the
        /// little notebook icon and takes almost nothing; the corner it picks
        /// is the one it was already nearer, so it feels like it stayed where
        /// it was put rather than jumping across the screen.
        /// </summary>
        private void ScreenChanged(Vector2 wasSize)
        {
            // The first layout is not a rotation. Nothing has been placed yet,
            // and Start has already decided whether the page opens at all.
            if (!_ready || wasSize.x <= 1f || wasSize.y <= 1f)
            {
                KeepOnScreen();
                Apply();
                return;
            }

            // Only a change of SHAPE counts. Two things that are not a phone
            // being turned over also change the canvas size: Unity settling
            // its layout a frame after Start, and somebody dragging the corner
            // of a window on a desktop. Folding the notebook away on either of
            // those would be worse than the bug this fixes - the second one
            // would do it continuously, on every pixel of the drag.
            //
            // Rotating a phone takes the aspect ratio from about 0.46 to about
            // 2.17, so the bar does not need to be subtle.
            float wasAspect = wasSize.x / wasSize.y;
            Rect now = _canvas.rect;
            float nowAspect = now.height > 1f ? now.width / now.height : wasAspect;

            if (Mathf.Abs(nowAspect - wasAspect) <= wasAspect * ReshapeBy)
            {
                KeepOnScreen();
                Apply();
                return;
            }

            bool nearerRight = OnRightHalf(wasSize.x);

            SetOpen(false, animate: true, quiet: true);
            ParkInCorner(nearerRight);
            Apply();
        }

        /// <summary>
        /// Which half of the OLD screen the notebook was showing in - measured
        /// from what was visible, which is the whole page when it is open and
        /// only the little tab when it is not.
        /// </summary>
        private bool OnRightHalf(float wasWidth)
        {
            float page = IsOpen ? panel.rect.width : 0f;
            float tabW = IsOpen ? tabOpenSize.x : tabShutSize.x;

            // The tab counts. Shut it is the whole of what the player can see,
            // and open it still sticks out past the page on one side - so
            // measuring the page alone put a notebook that was plainly on the
            // right of the screen at dead centre, and the corner it chose came
            // down to a pixel or two.
            float left = _tabOnLeft ? _spineAt.x - tabGap - tabW : _spineAt.x;
            float right = _tabOnLeft ? _spineAt.x + page
                                     : _spineAt.x + page + tabGap + tabW;

            return (left + right) * 0.5f > wasWidth * 0.5f;
        }

        /// <summary>
        /// Puts the shut notebook in a top corner of the canvas as it is now.
        ///
        /// The spine is what gets positioned, and a shut page has shrunk to
        /// nothing, so the tab ends up at the spine plus its gap - see Apply.
        /// Placing it on the right therefore means leaving exactly the tab's
        /// own width and gap clear of the edge, rather than subtracting the
        /// width of a page that is no longer being drawn.
        /// </summary>
        private void ParkInCorner(bool right)
        {
            if (panel == null || _canvas == null) return;

            Rect c = _canvas.rect;
            if (c.width <= 1f) return;

            float x = right
                ? Mathf.Max(0f, c.width - tabShutSize.x - tabGap)
                : 0f;

            _spineAt = new Vector2(x, 0f);
            panel.anchoredPosition = _spineAt;

            KeepTabInFront();
        }

        /// <summary>
        /// Puts the tab above whatever else the canvas is holding.
        ///
        /// The hint panel is built after the notebook and lives in the top
        /// right, so parking the shut notebook in that corner hid it behind
        /// the hint entirely - the icon was there, pressable, and invisible,
        /// which reads as the notebook having been thrown away.
        ///
        /// Only the tab is raised, not the page. The page going over the hint
        /// panel would trade this for an opaque sheet covering the hint
        /// button, and the tab is the part that must never be lost: it is the
        /// only way back to a shut notebook. The pause menu takes the front
        /// again every time it opens, so it still covers both.
        /// </summary>
        private void KeepTabInFront()
        {
            if (tab != null) tab.SetAsLastSibling();
        }

        /// <summary>
        /// Pulls the page back onto the screen.
        ///
        /// Where it starts was chosen in a 1920x1080 window. On a short screen
        /// - a phone turned sideways is about four hundred pixels tall - that
        /// same spot puts the TOP of the page, and the title and the clue list
        /// with it, above the top edge. What is left on screen is a blank cream
        /// rectangle with no way to tell what it is or how to put it away.
        ///
        /// Run at startup and again whenever the window changes shape, so that
        /// turning a phone over, or unfolding one, does not strand it.
        /// </summary>
        private void KeepOnScreen()
        {
            if (panel == null || _canvas == null) return;

            Rect c = _canvas.rect;
            if (c.width <= 1f || c.height <= 1f) return;

            Vector2 at = panel.anchoredPosition;

            // The pivot is the top-left corner, so down the screen is negative.
            // When the page is bigger than the screen the range collapses to
            // zero and it is pinned to the top-left, which keeps the title.
            // What is actually on screen, which is the page when it is open
            // and the little tab when it is not. Clamping a SHUT notebook by
            // the width of its page reserves room for something that is not
            // being drawn - so a notebook parked in the right-hand corner got
            // dragged back inboard by most of a page width, and did it a frame
            // after it parked, when ScreenFit changed the canvas reference and
            // this ran again.
            float wideAsDrawn = IsOpen ? panel.rect.width : tabShutSize.x + tabGap;
            float tallAsDrawn = IsOpen ? panel.rect.height : tabShutSize.y;

            at.x = Mathf.Clamp(at.x, 0f, Mathf.Max(0f, c.width - wideAsDrawn));
            at.y = Mathf.Clamp(at.y, -Mathf.Max(0f, c.height - tallAsDrawn), 0f);

            panel.anchoredPosition = at;
            _spineAt = at;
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

        /// <param name="quiet">
        /// No click. For a fold the player did not ask for - turning the phone
        /// over, say. A click is the sound of a press being received, and
        /// playing one when nothing was pressed teaches the wrong thing.
        /// </param>
        public void SetOpen(bool open, bool animate = true, bool quiet = false)
        {
            IsOpen = open;
            _target = open ? 1f : 0f;

            // Opening needs room the shut icon did not. Parked in the right
            // corner it takes only its own tab's width, so unfolding from
            // there would have put most of the page past the edge of the
            // screen. Clamping on the way open costs nothing when there is
            // already room, and the page always unfolds into view.
            if (open) KeepOnScreen();

            if (!animate) _t = _target;

            Apply();

            if (quiet) TabText();
            else Label();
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

            // It swings AND shrinks away, into the tab rather than down to an
            // edge. Folded flat it left a skewed sliver standing against the
            // side of the screen, which read as something broken and took a
            // strip of a phone that has none to spare. Now the page gathers
            // itself into the little notebook on the tab, and the tab is the
            // whole of what a shut notebook looks like.
            float grow = Mathf.Max(0f, e);
            panel.localRotation = Quaternion.Euler(0f, angle, -3f * shut);
            panel.localScale = new Vector3(grow, grow * (1f - 0.05f * shut), 1f);

            if (tab == null) return;

            // The tab carries a word when there is room for one and the icon
            // when there is not, so a shut notebook is a thing you press
            // rather than a label you read past.
            float open = Mathf.Clamp01(e);
            tab.sizeDelta = Vector2.Lerp(tabShutSize, tabOpenSize, open);

            if (tabLabel != null)
            {
                Color ink = tabLabel.color;
                ink.a = Mathf.Clamp01(open * 2f - 1f);
                tabLabel.color = ink;
            }

            if (tabIcon != null)
            {
                float showIcon = Mathf.Clamp01(1f - open * 2f);
                tabIcon.localScale = Vector3.one * Mathf.Lerp(0.6f, 1f, showIcon);
                if (_iconGroup != null) _iconGroup.alpha = showIcon;
            }

            // The page foreshortens as it swings, so the tab follows its
            // visible edge rather than sitting at a fixed offset. The cosine of
            // the fold angle is how wide the page still looks, and the shrink
            // is how much of that is left - so once it is shut the tab sits on
            // the spine, which is exactly where the icon belongs.
            float showing = panel.rect.width * Mathf.Cos(angle * Mathf.Deg2Rad) * grow;

            // The tab rides the page's outer edge, which is fine until the page
            // is dragged against the right of the screen: the tab then sits
            // just past it, off the edge, and the notebook cannot be shut at
            // all. So when there is no room on the right it changes sides.
            float tabWidth = tab.sizeDelta.x;
            float onRight = _spineAt.x + showing + tabGap;
            float onLeft = _spineAt.x - tabGap - tabWidth;

            bool wantLeft = false;
            if (_canvas != null)
            {
                float edge = _canvas.rect.width;
                if (onRight + tabWidth > edge && onLeft >= 0f) wantLeft = true;
            }

            if (wantLeft != _tabOnLeft)
            {
                _tabOnLeft = wantLeft;
                TabText();   // the arrow turns round, without a click
            }

            float tabX = _tabOnLeft ? onLeft : onRight;
            if (_canvas != null)
            {
                tabX = Mathf.Clamp(tabX, 0f,
                                   Mathf.Max(0f, _canvas.rect.width - tabWidth));
            }

            tab.anchoredPosition = new Vector2(tabX, _spineAt.y - 16f);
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
            TabText();
            if (_ready) AudioManager.Click();
        }

        /// <summary>The words on the tab. Silent: changing sides is not a press.</summary>
        private void TabText()
        {
            if (tabLabel != null)
                // The tab says what it will do, not what the panel currently
                // is. "Notebook" on a closed notebook reads as a title, and
                // nobody presses a title.
                // The arrow points the way the page will go, which depends on
                // which side of the page the tab is sitting on.
                tabLabel.text = _tabOnLeft
                    ? (IsOpen ? ">  Hide" : "<  Notebook")
                    : (IsOpen ? "Hide  <" : "Notebook  >");
        }

        public void OnBeginDrag(PointerEventData e)
        {
            _dragged = false;
            _dragMoved = 0f;
            _dragFromTab = false;
        }

        /// <summary>
        /// The same drag, started on the tab rather than on the page. Only
        /// this kind may swallow the press that ends it - see TabPressed.
        /// </summary>
        public void BeginDragFromTab(PointerEventData e)
        {
            OnBeginDrag(e);
            _dragFromTab = true;
        }

        public void OnDrag(PointerEventData e)
        {
            if (_canvas == null) return;

            // A press is not a drag just because the finger moved a hair. Once
            // the tab could be dragged as well as pressed, every tap on it was
            // being read as a drag and swallowed by the guard below, so the
            // shut notebook could not be opened by touch at all. A few pixels
            // of slop costs nothing and is what a hand actually does.
            _dragMoved += e.delta.magnitude;
            if (_dragMoved < DragSlop) return;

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
        ///
        /// Only a drag that STARTED on the tab, though. The flag used to be
        /// set by any drag and cleared only by the next one, so dragging the
        /// notebook by its page left it standing - and the next tap on Hide
        /// was silently eaten, with the one after it working. Found by
        /// dragging the notebook to the right edge and then failing to close
        /// it, which is exactly the move the side-flip was built to support.
        /// </summary>
        public void TabPressed()
        {
            bool wasOwnDrag = _dragged && _dragFromTab;

            // Cleared either way. Leaving it set is what caused the bug.
            _dragged = false;

            if (wasOwnDrag) return;

            Toggle();
        }
    }
}
