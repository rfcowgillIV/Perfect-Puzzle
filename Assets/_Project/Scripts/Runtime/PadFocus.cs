using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PerfectPuzzle.Runtime
{
    /// <summary>Something a controller can pick that is not a button.</summary>
    public interface IPadTarget
    {
        bool Ready { get; }
        RectTransform Rect { get; }

        /// <summary>The A button.</summary>
        void Press();

        /// <summary>Left and right belong to it while it is picked. False if it has no use for them.</summary>
        bool Nudge(float by);
    }

    /// <summary>
    /// Lets a controller press anything a finger can.
    ///
    /// None of the screens knows it is here. It looks for what could be pressed
    /// this moment by asking what a finger would hit there, which is the one
    /// question that already takes account of panels lying on top of other
    /// panels, puts a gold ring round one of them, and moves the ring about.
    /// So a screen added later works with a controller without anybody
    /// remembering that controllers exist.
    ///
    /// While there is something to choose, the stick chooses. In the cases a
    /// question can be left open and walked away from, so there B lets go of it.
    /// </summary>
    [DefaultExecutionOrder(-500)]
    public class PadFocus : MonoBehaviour
    {
        /// <summary>There is a ring round something, so the stick and the A button are spoken for.</summary>
        public static bool HasIt { get; private set; }

        /// <summary>Something is being moved about by hand, and whoever is moving it is reading the stick.</summary>
        public static bool Carrying;

        /// <summary>Where to begin on a screen whose biggest button is not the one you want. Set by the screen.</summary>
        public static Component First;

        public static readonly List<IPadTarget> Others = new List<IPadTarget>();

        // Always there, in the corners, and each has a button of its own. Never
        // to be picked: with somebody talking, the ring went to the seven pieces
        // as easily as to "Go on", and A opened the plan of the house over him.
        private static readonly HashSet<string> Corners = new HashSet<string> { "PauseButton", "Pieces", "NoteButton", "PutDown", "NotebookTab", "HintButton" };

        private struct Target { public Component What; public IPadTarget Other; public Rect At; }

        private readonly List<Target> _targets = new List<Target>();
        private readonly List<RaycastResult> _hits = new List<RaycastResult>();
        private PlayerController _player;
        private Component _at, _cameFrom;
        private float _lookAgain, _focusedAt, _moveAgain;
        private bool _held, _walkAnyway, _choosing;
        private RectTransform _ring;
        private RectTransform[] _bars;
        private Canvas _canvas;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Make()
        {
            var go = new GameObject("PadFocus");
            DontDestroyOnLoad(go);
            go.AddComponent<PadFocus>();
        }

        private void Awake()
        {
            _canvas = new GameObject("Ring", typeof(Canvas)).GetComponent<Canvas>();
            _canvas.transform.SetParent(transform, false);
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 30000;
            _ring = (RectTransform)_canvas.transform;
            _bars = new RectTransform[8];                     // dark ones outside gold ones, so it shows on anything
            for (int i = 0; i < 8; i++)
            {
                var bar = new GameObject("Bar", typeof(RectTransform), typeof(Image));
                bar.transform.SetParent(_ring, false);
                var im = bar.GetComponent<Image>();
                im.color = i < 4 ? new Color(0.08f, 0.04f, 0.04f, 0.9f) : new Color(1f, 0.86f, 0.42f);
                im.raycastTarget = false;
                var rt = (RectTransform)bar.transform;
                rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero;
                _bars[i] = rt;
            }
            _canvas.gameObject.SetActive(false);
            SceneManager.sceneLoaded += Forget;
        }

        private void OnDestroy() => SceneManager.sceneLoaded -= Forget;

        private void Forget(Scene scene, LoadSceneMode how)
        {
            _at = _cameFrom = null;
            _player = null;
            First = null;
            _walkAnyway = false;
            Carrying = false;
            HasIt = false;
            _lookAgain = 0f;
        }

        private void Update()
        {
            InputStyle.Sample();

            // Unity's own idea of this presses whatever was last clicked with a
            // mouse, as well as whatever this presses.
            EventSystem events = EventSystem.current;
            if (events != null) events.sendNavigationEvents = Gamepad.current == null;

            if (!Pad.Used || events == null) { Leave(); return; }
            if (Carrying) { HasIt = true; _canvas.gameObject.SetActive(false); return; }

            if (_player == null) _player = FindFirstObjectByType<PlayerController>();
            bool onHisFeet = _player != null && _player.isActiveAndEnabled && Time.timeScale > 0f;

            // Eight times a second is plenty to notice a panel opening, and at
            // once if the thing that was picked has gone.
            if (Time.unscaledTime >= _lookAgain || _at == null || !_at.gameObject.activeInHierarchy)
            {
                _lookAgain = Time.unscaledTime + 0.12f;
                Look(events);
            }

            _choosing = _targets.Count > 0;
            if (!_choosing || !onHisFeet) _walkAnyway = false;
            else if (Pad.Back) _walkAnyway = !_walkAnyway;
            if (!_choosing || _walkAnyway) { Leave(); return; }

            HasIt = true;
            int now = _targets.FindIndex(t => t.What == _at);
            if (now < 0) { now = Begin(); Pick(now); }

            Steer(now);
            now = _targets.FindIndex(t => t.What == _at);
            Draw(Of(_at));

            // Long enough after it appears that the press which brought it up is not the press that answers it.
            if (now >= 0 && Pad.Press && Time.unscaledTime - _focusedAt > 0.18f)
            {
                Debug.Log($"Pad: pressed {_at.name}.");
                _cameFrom = _at;
                if (_targets[now].Other != null) _targets[now].Other.Press();
                else ExecuteEvents.Execute(_at.gameObject, new BaseEventData(events), ExecuteEvents.submitHandler);
                _lookAgain = 0f;
            }
        }

        private void Leave()
        {
            HasIt = false;
            _at = null;
            if (_canvas.gameObject.activeSelf) _canvas.gameObject.SetActive(false);
        }

        private void Pick(int which)
        {
            _at = _targets[which].What;
            _focusedAt = Time.unscaledTime;
        }

        // ------------------------------------------------------------ what there is

        private void Look(EventSystem events)
        {
            _targets.Clear();
            foreach (Selectable s in Selectable.allSelectablesArray)
            {
                if (s == null || !s.IsActive() || !s.IsInteractable() || Corners.Contains(s.name)) continue;
                Add(events, s, null);
            }
            for (int i = Others.Count - 1; i >= 0; i--)
            {
                if (Others[i] is Component c && c != null) { if (Others[i].Ready) Add(events, c, Others[i]); }
                else Others.RemoveAt(i);
            }
        }

        private void Add(EventSystem events, Component what, IPadTarget other)
        {
            Rect at = Of(what);
            Vector2 middle = at.center;
            if (middle.x < 0f || middle.y < 0f || middle.x > Screen.width || middle.y > Screen.height) return;

            _hits.Clear();
            events.RaycastAll(new PointerEventData(events) { position = middle }, _hits);
            if (_hits.Count == 0 || !_hits[0].gameObject.transform.IsChildOf(what.transform)) return;
            _targets.Add(new Target { What = what, Other = other, At = at });
        }

        private static readonly Vector3[] Four = new Vector3[4];

        private static Rect Of(Component c)
        {
            ((RectTransform)c.transform).GetWorldCorners(Four);
            return Rect.MinMaxRect(Four[0].x, Four[0].y, Four[2].x, Four[2].y);
        }

        /// <summary>
        /// The one the screen asked for, or else the biggest, or else the one
        /// nearest the top left. And in a menu, coming back from a page of it,
        /// the one that page was behind.
        /// </summary>
        private int Begin()
        {
            int asked = First == null ? -1 : _targets.FindIndex(t => t.What == First);
            if (asked >= 0) { First = null; return asked; }
            bool menu = _player == null || Time.timeScale == 0f;
            int back = menu && _cameFrom != null ? _targets.FindIndex(t => t.What == _cameFrom) : -1;
            if (back >= 0) return back;

            int best = 0;
            float most = float.MinValue;
            for (int i = 0; i < _targets.Count; i++)
            {
                Rect r = _targets[i].At;
                float size = Mathf.Round(r.width * r.height / 400f) * 400f + (r.center.y * 2f - r.center.x) * 0.01f;
                if (size <= most) continue;
                most = size;
                best = i;
            }
            return best;
        }

        // ------------------------------------------------------------ getting about in it

        private void Steer(int now)
        {
            Vector2 lean = Pad.Lean;
            bool on = lean.magnitude > 0.5f, across = Mathf.Abs(lean.x) > Mathf.Abs(lean.y);

            if (on && across && _targets[now].Other != null && _targets[now].Other.Nudge(lean.x * Time.unscaledDeltaTime)) return;
            if (!on) { _held = false; return; }
            if (_held && Time.unscaledTime < _moveAgain) return;
            _moveAgain = Time.unscaledTime + (_held ? 0.15f : 0.38f);
            _held = true;

            if (across && _at is Slider s)
            {
                s.value += Mathf.Sign(lean.x) * (s.maxValue - s.minValue) * 0.05f;
                return;
            }

            Vector2 way = across ? new Vector2(Mathf.Sign(lean.x), 0f) : new Vector2(0f, Mathf.Sign(lean.y));
            int to = Next(now, way);
            if (to >= 0) Pick(to);
        }

        private int Next(int from, Vector2 way)
        {
            Rect a = _targets[from].At;
            int best = -1, nearest = -1;
            float least = float.MaxValue, close = float.MaxValue;
            for (int i = 0; i < _targets.Count; i++)
            {
                if (i == from) continue;
                Rect b = _targets[i].At;
                Vector2 off = b.center - a.center;
                if (off.magnitude < close) { close = off.magnitude; nearest = i; }

                float ahead = Vector2.Dot(off, way);
                if (ahead < 4f) continue;
                // How far apart they are, edge to edge, in the way he is going and to the side of it.
                float gapX = Mathf.Max(0f, Mathf.Max(b.xMin - a.xMax, a.xMin - b.xMax)), gapY = Mathf.Max(0f, Mathf.Max(b.yMin - a.yMax, a.yMin - b.yMax));
                float along = way.x != 0f ? gapX : gapY, aside = way.x != 0f ? gapY : gapX;
                if (along <= 0f && aside > 0f) continue;             // that is beside it, not beyond it
                float score = along + aside * 3f + (way.x != 0f ? Mathf.Abs(off.y) : Mathf.Abs(off.x)) * 0.12f;
                if (score >= least) continue;
                least = score;
                best = i;
            }
            // Something that keeps left and right for itself has to be left by up and down, wherever the buttons are.
            return best >= 0 || _targets[from].Other == null ? best : nearest;
        }

        // ------------------------------------------------------------ the ring

        private void Draw(Rect r)
        {
            if (!_canvas.gameObject.activeSelf) _canvas.gameObject.SetActive(true);
            float t = Mathf.Max(3f, Mathf.Min(Screen.width, Screen.height) / 190f), out_ = t * 0.6f;
            for (int k = 0; k < 2; k++)
            {
                float e = out_ + (k == 0 ? t * 1.45f : t), w = k == 0 ? t * 1.9f : t;
                float x0 = r.xMin - e, x1 = r.xMax + e, y0 = r.yMin - e, y1 = r.yMax + e;
                Bar(k * 4, x0, y0, x1 - x0, w);
                Bar(k * 4 + 1, x0, y1 - w, x1 - x0, w);
                Bar(k * 4 + 2, x0, y0, w, y1 - y0);
                Bar(k * 4 + 3, x1 - w, y0, w, y1 - y0);
            }
        }

        private void Bar(int i, float x, float y, float w, float h)
        {
            _bars[i].anchoredPosition = new Vector2(x, y);
            _bars[i].sizeDelta = new Vector2(w, h);
        }
    }
}
