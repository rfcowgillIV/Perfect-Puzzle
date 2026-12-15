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

        private Rect _lastSafe = new Rect(-1f, -1f, -1f, -1f);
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

        private void Update()
        {
            if (Screen.width <= 0 || Screen.height <= 0) return;

            Rect safe = Screen.safeArea;
            if (Screen.width == _lastWidth && Screen.height == _lastHeight && safe == _lastSafe)
                return;

            _lastWidth = Screen.width;
            _lastHeight = Screen.height;
            _lastSafe = safe;

            ApplyMatch();
            ApplySafeArea(safe);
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

            float aspect = (float)Screen.width / Screen.height;

            // 0 at the shape it was drawn for and anything wider, rising to 1
            // as the screen narrows past that.
            float narrowness = Mathf.InverseLerp(wideAspect, narrowAspect, aspect);

            _scaler.matchWidthOrHeight = Mathf.Lerp(0f, narrowMatch, narrowness);

            // Says out loud what it decided. This has been wrong twice while
            // being reasoned about from screenshots, and the browser console
            // carries Unity's log, so the build can simply be asked.
            Debug.Log($"ScreenFit: screen {Screen.width}x{Screen.height}, " +
                      $"reference {_scaler.referenceResolution.x}x{_scaler.referenceResolution.y}, " +
                      $"match {_scaler.matchWidthOrHeight:0.00}, dpi {Screen.dpi:0}, " +
                      $"scale {_scaler.scaleFactor:0.000} on '{name}'.");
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
