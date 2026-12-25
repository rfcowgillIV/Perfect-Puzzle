using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// Makes the interface survive screens it was not drawn for.
    ///
    /// Two separate problems, both invisible on a desktop monitor.
    ///
    /// ONE: the canvas was set to scale with screen size against a 1920x1080
    /// reference and left at the default match, which is width only. Width-only
    /// matching keeps every panel at the same FRACTION of the width and shrinks
    /// every letter in proportion - so on a phone the notebook still takes its
    /// quarter of the screen while its text drops to a fifth of the size it was
    /// designed at. The panel looks right and nothing in it can be read. Below
    /// the shape it was drawn for, the match moves toward height, which trades
    /// a little width for letters you can actually see.
    ///
    /// TWO: nothing respected the safe area. On a phone with a notch or an
    /// island, held sideways, the cut-out sits over one end of the screen -
    /// which is exactly where the notebook and the hint panel live. So every
    /// child of the canvas is moved under a rect that stops at the safe area,
    /// once, at startup; anchors are relative to the parent, so each panel then
    /// hugs the corner of the usable screen rather than the corner of the glass.
    ///
    /// Both are re-checked while running rather than set once, because a phone
    /// gets turned over and a folding phone changes shape in the hand.
    /// </summary>
    [RequireComponent(typeof(Canvas))]
    public class ScreenFit : MonoBehaviour
    {
        [Tooltip("At or above this shape, nothing changes and the built look is kept.")]
        public float wideAspect = 16f / 9f;

        [Tooltip("At or below this shape, scaling is as balanced as it gets.")]
        public float narrowAspect = 0.6f;

        [Tooltip("How far toward height-matching a narrow screen goes. 0.5 is even-handed.")]
        public float narrowMatch = 0.5f;

        [Tooltip("Short side in inches counted as roomy. At or above this, nothing changes.")]
        public float roomyShortSide = 6f;

        [Tooltip("Short side in inches counted as small. A phone held sideways is about this.")]
        public float smallShortSide = 2.5f;

        [Tooltip("What the design is treated as being drawn at on a roomy screen.")]
        public Vector2 roomyReference = new Vector2(1920f, 1080f);

        [Tooltip("What it is treated as on a small one. Smaller here means bigger on screen.")]
        public Vector2 smallReference = new Vector2(1200f, 675f);

        private CanvasScaler _scaler;
        private RectTransform _canvasRect;
        private RectTransform _safeArea;

        /// <summary>How long after a change to look once more.</summary>
        private const float SettleSeconds = 0.4f;
        private float _settleAt;

        private Rect _lastSafe = new Rect(-1f, -1f, -1f, -1f);
        [Tooltip("Space left either side of a text block when the canvas is " +
                 "narrower than that block was drawn for.")]
        public float textMargin = 40f;

        // What each text block was drawn at, so a narrow screen can be undone
        // again on a wide one rather than shrinking a little more each turn.
        private readonly Dictionary<RectTransform, float> _drawnWidth =
            new Dictionary<RectTransform, float>();

        private int _lastWidth = -1;
        private int _lastHeight = -1;

        private void Awake()
        {
            _scaler = GetComponent<CanvasScaler>();
            _canvasRect = GetComponent<RectTransform>();
            MakeSafeAreaParent();

            // Before anything's Start runs. The notebook measures itself
            // against the canvas to decide whether to open, and a canvas still
            // carrying the desktop match reports a width that is wrong by
            // half - so it opened on a phone, covering the room it had just
            // been widened to show.
            if (Screen.width > 0 && Screen.height > 0)
            {
                ApplyMatch();
                ApplySafeArea(Screen.safeArea);
                _lastWidth = Screen.width;
                _lastHeight = Screen.height;
                _lastSafe = Screen.safeArea;
            }
        }

        /// <summary>
        /// Slides a rect between the canvas and everything on it. Done in code
        /// at startup rather than in the builders so that no screen has to be
        /// rebuilt, and so a panel added later is covered without anyone
        /// remembering this exists.
        /// </summary>
        private void MakeSafeAreaParent()
        {
            if (_canvasRect == null) return;

            var existing = _canvasRect.Find("SafeArea") as RectTransform;
            if (existing != null) { _safeArea = existing; return; }

            var go = new GameObject("SafeArea", typeof(RectTransform));
            _safeArea = go.GetComponent<RectTransform>();
            _safeArea.SetParent(_canvasRect, false);
            _safeArea.anchorMin = Vector2.zero;
            _safeArea.anchorMax = Vector2.one;
            _safeArea.offsetMin = Vector2.zero;
            _safeArea.offsetMax = Vector2.zero;
            _safeArea.localScale = Vector3.one;

            // Collected first: reparenting while walking the children would
            // skip half of them.
            var moving = new List<Transform>();
            foreach (Transform child in _canvasRect)
                if (child != _safeArea) moving.Add(child);

            foreach (Transform child in moving) child.SetParent(_safeArea, false);

            // Behind nothing: it holds everything now, so its order is the old
            // order of the canvas itself.
            _safeArea.SetAsFirstSibling();
        }

        private void OnEnable() => Comfort.Changed += Again;
        private void OnDisable() => Comfort.Changed -= Again;

        /// <summary>As if the screen had just been turned over, which is near enough what it is.</summary>
        private void Again() => _lastWidth = -1;

        private void Update()
        {
            if (Screen.width <= 0 || Screen.height <= 0) return;

            Rect safe = Screen.safeArea;
            bool changed = Screen.width != _lastWidth ||
                           Screen.height != _lastHeight ||
                           safe != _lastSafe;

            if (changed)
            {
                _lastWidth = Screen.width;
                _lastHeight = Screen.height;
                _lastSafe = safe;

                ApplyMatch();
                ApplySafeArea(safe);

                // Turning a phone over is not one event. iOS reports a size
                // and then a safe area, and settles over a few hundred
                // milliseconds - so the first apply can land on a shape that
                // existed only mid-rotation. One late re-check costs nothing
                // and catches the version that is wrong until you touch
                // something.
                _settleAt = Time.unscaledTime + SettleSeconds;
                return;
            }

            if (_settleAt > 0f && Time.unscaledTime >= _settleAt)
            {
                _settleAt = 0f;
                ApplyMatch();
                ApplySafeArea(Screen.safeArea);
            }
        }

        private void ApplyMatch()
        {
            if (_scaler == null) return;

            // Matching deals with the screen's SHAPE. It does nothing about its
            // SIZE, and a phone held sideways is a perfectly ordinary shape
            // that happens to be four hundred pixels tall: everything lands at
            // under half the size it was drawn, which is the whole of why the
            // game is uncomfortable to play there. So on a small screen the
            // design is treated as having been drawn smaller, and everything
            // on it comes out correspondingly bigger. A desktop is untouched.
            // Measured in inches rather than pixels, because pixels lie: a
            // phone reports three of them for every one it draws, so counting
            // them makes the smallest screen in the house look like the
            // biggest. Roughly: a phone's short side is two or three inches, a
            // laptop's seven or more.
            float dpi = Screen.dpi > 1f ? Screen.dpi : 96f;
            float shortSide = Mathf.Min(Screen.width, Screen.height) / dpi;
            float smallness = Mathf.InverseLerp(roomyShortSide, smallShortSide, shortSide);
            _scaler.referenceResolution = Vector2.Lerp(roomyReference, smallReference, smallness);

            // And bigger again for whoever asked. Less of it on a phone, which
            // has already had most of what there is to give.
            if (Comfort.BigText) _scaler.referenceResolution /= Mathf.Lerp(1.25f, 1.10f, smallness);

            float aspect = (float)Screen.width / Screen.height;

            // 0 at the shape it was drawn for and anything wider, rising to 1
            // as the screen narrows past that.
            float narrowness = Mathf.InverseLerp(wideAspect, narrowAspect, aspect);

            _scaler.matchWidthOrHeight = Mathf.Lerp(0f, narrowMatch, narrowness);

            ClampWideText();

            // Says out loud what it decided. This has been wrong twice while
            // being reasoned about from screenshots, and the browser console
            // carries Unity's log, so the build can simply be asked.
            //
            // And on an iPhone there IS no console. Every measurement that
            // mattered this week came off this line, and on the one device
            // that actually matters it was unreadable - so it is also kept
            // where the pause menu can show it and a photograph can carry it
            // back. Rect comes from the canvas, which is what everything is
            // laid out against; Screen is raw device pixels.
            Rect c = _canvasRect != null ? _canvasRect.rect : new Rect();
            Latest = $"screen {Screen.width}x{Screen.height} px  ·  dpi {Screen.dpi:0}  ·  " +
                     $"canvas {c.width:0}x{c.height:0}  ·  ref {_scaler.referenceResolution.x:0}x" +
                     $"{_scaler.referenceResolution.y:0}  ·  match {_scaler.matchWidthOrHeight:0.00}  ·  " +
                     $"scale {_scaler.scaleFactor:0.000}  ·  safe {Screen.safeArea.x:0},{Screen.safeArea.y:0} " +
                     $"{Screen.safeArea.width:0}x{Screen.safeArea.height:0}";

            Debug.Log($"ScreenFit: {Latest} on '{name}'.");
        }

        /// <summary>
        /// What the last canvas to lay itself out decided, in one line.
        /// The pause menu shows it, because the device this all had to
        /// work on is the one with no console.
        /// </summary>
        public static string Latest { get; private set; } = "not measured yet";

        /// <summary>
        /// Holds a block of text inside the canvas it is drawn on.
        ///
        /// The story text was laid out at 1000-1200 units wide, which is right
        /// on the shape it was drawn for. Upright on a phone the canvas is
        /// about 820 units across, so those blocks hung off BOTH edges and the
        /// prologue read "...husband has been at that table since breakfast."
        /// The text was already set to wrap; it was simply wrapping to a width
        /// wider than the screen.
        ///
        /// Clamping here rather than editing each block means a block added
        /// later is covered too, and nothing has to be kept in step by hand.
        /// The width is worked out from the scaler rather than read off the
        /// rect, because the rect does not carry the new size until a layout
        /// pass has run and this is called before one.
        /// </summary>
        /// <summary>
        /// The width actually available in pixels. The same floor as
        /// ApplySafeArea uses: a reported safe area of almost nothing is a
        /// lie worth ignoring, and squeezing every panel to a sliver is worse
        /// than ignoring it.
        /// </summary>
        private static float SafeWidthPx()
        {
            float safe = Screen.safeArea.width;
            if (safe < Screen.width * 0.2f) return Screen.width;
            return safe;
        }

        private void ClampWideText()
        {
            if (_scaler == null || _canvasRect == null) return;

            Vector2 reference = _scaler.referenceResolution;
            if (reference.x <= 0f || reference.y <= 0f) return;

            float match = _scaler.matchWidthOrHeight;
            float scale = Mathf.Pow(Screen.width / reference.x, 1f - match) *
                          Mathf.Pow(Screen.height / reference.y, match);
            if (scale <= 0.0001f) return;

            // The SAFE width, not the screen width. Everything on this canvas
            // was reparented into the safe-area rect, which on a phone is
            // inset from the canvas - so clamping to the canvas gives panels
            // permission to be wider than the space they are actually drawn
            // in, and they run off the edge.
            //
            // Invisible in a desktop browser, because there the safe area IS
            // the whole screen. That is why this survived every test: the
            // thing being faked was the thing being measured.
            //
            // Taken from Screen rather than from the safe-area rect, because
            // after a rotation this runs before the layout has rebuilt and
            // that rect still holds the old shape for a frame.
            float frameWidth = SafeWidthPx() / scale;

            float usable = frameWidth - 2f * textMargin;
            if (usable <= 0f) return;

            foreach (Text text in _canvasRect.GetComponentsInChildren<Text>(true))
            {
                RectTransform rt = text.rectTransform;

                // A label that stretches with its parent - a button's, say -
                // is that parent's business and already fits by construction.
                if (!Mathf.Approximately(rt.anchorMin.x, rt.anchorMax.x)) continue;

                if (!_drawnWidth.TryGetValue(rt, out float drawn))
                {
                    drawn = rt.sizeDelta.x;
                    _drawnWidth[rt] = drawn;
                }

                float want = Mathf.Min(drawn, usable);
                if (!Mathf.Approximately(rt.sizeDelta.x, want))
                {
                    rt.sizeDelta = new Vector2(want, rt.sizeDelta.y);
                }
            }

            // Panels that asked to be kept inside the canvas. Their own margin,
            // because a dialogue bar wants to sit closer to the edges than a
            // block of story text does.
            foreach (FitToCanvas fit in _canvasRect.GetComponentsInChildren<FitToCanvas>(true))
            {
                RectTransform rt = fit.GetComponent<RectTransform>();
                if (rt == null) continue;
                if (!Mathf.Approximately(rt.anchorMin.x, rt.anchorMax.x)) continue;

                if (!_drawnWidth.TryGetValue(rt, out float drawn))
                {
                    drawn = rt.sizeDelta.x;
                    _drawnWidth[rt] = drawn;
                }

                float room = frameWidth - 2f * fit.margin;
                float want = Mathf.Min(drawn, Mathf.Max(0f, room));
                if (!Mathf.Approximately(rt.sizeDelta.x, want))
                {
                    rt.sizeDelta = new Vector2(want, rt.sizeDelta.y);
                }
            }
        }

        private void ApplySafeArea(Rect safe)
        {
            if (_safeArea == null) return;

            Vector2 min = safe.position;
            Vector2 max = safe.position + safe.size;

            min.x /= Screen.width;
            min.y /= Screen.height;
            max.x /= Screen.width;
            max.y /= Screen.height;

            // A reported safe area of nothing would hide the whole interface,
            // which is worse than ignoring it.
            if (max.x - min.x < 0.2f || max.y - min.y < 0.2f) return;

            _safeArea.anchorMin = min;
            _safeArea.anchorMax = max;
            _safeArea.offsetMin = Vector2.zero;
            _safeArea.offsetMax = Vector2.zero;
        }
    }
}
