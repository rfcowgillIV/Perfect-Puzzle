using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// The detective, thinking out loud about whatever was just tapped, when it
    /// is nobody and it is not a clue. What he thinks is in Thoughts.
    ///
    /// It never gets in the way of the case. A tap still walks him over there
    /// first, exactly as it did; somebody talking is never talked over; and the
    /// bubble is a picture that takes no taps of its own.
    /// </summary>
    public class Musing : MonoBehaviour
    {
        [Serializable]
        public class Thing
        {
            public string name;
            public MeshRenderer[] parts;
            [TextArea] public string[] lines;
            [Tooltip("The floor. It gets tapped to be walked on.")]
            public bool ground;
        }

        public Thing[] things;
        public PlayerController player;
        [Tooltip("Cases 1 to 5.")]
        public CaseRunner runner;
        [Tooltip("Case 6 has a panel instead of a runner.")]
        public GameObject hideWhileOpen;

        [Header("The bubble")]
        public CanvasGroup bubble;
        public RectTransform cloud;
        public Text words;
        public RectTransform near, far;

        // In the canvas's own units. The cloud's edge is a pattern this long,
        // and it is only ever grown by whole ones, so no bump is cut in half.
        private const float Bump = 30f, Edge = 24f, Widest = 460f, UnderPrompt = 104f, Margin = 10f;

        private readonly Dictionary<Thing, int> _seen = new Dictionary<Thing, int>();
        private Thing _on;
        private int _again, _got, _nothing, _underfoot;
        private float _until, _mine, _shownAt;

        private bool Showing => Time.time < _until;

        private void OnEnable()
        {
            if (player == null) return;
            player.LookedAt += LookAt;
            player.LookedAbout += LookAbout;
            player.Talked += Hush;
        }

        private void OnDisable()
        {
            if (player == null) return;
            player.LookedAt -= LookAt;
            player.LookedAbout -= LookAbout;
            player.Talked -= Hush;
        }

        private void Awake() => bubble.alpha = 0f;

        // ------------------------------------------------------------ what was it

        private void LookAt(Ray ray, ClueObject clue, float clueAway)
        {
            Thing found = null;
            float best = float.MaxValue;
            foreach (Thing t in things)
                foreach (MeshRenderer part in t.parts)
                    if (Hit(part, ray, best, out float d)) { best = d; found = t; }

            if (clue != null && clueAway < best + 0.2f)
            {
                // One he has only just picked up speaks for itself.
                if (clue.Collected && clue.CollectedOn != Time.frameCount)
                    Think(null, Thoughts.Got[_got++ % Thoughts.Got.Length]);
                return;
            }
            if (found != null) About(found);
        }

        /// <summary>The button, with nobody there and nothing to pick up: the nearest furniture will do.</summary>
        private void LookAbout()
        {
            Thing found = null;
            float best = 1.1f * 1.1f;
            Vector3 him = player.transform.position;
            foreach (Thing t in things)
            {
                if (t.ground || t.lines.Length == 0 || t.name.StartsWith("wall_") || t.name.EndsWith("_kit")) continue;
                foreach (MeshRenderer part in t.parts)
                {
                    Vector3 way = part.bounds.ClosestPoint(him) - him;
                    way.y = 0f;
                    if (way.sqrMagnitude >= best) continue;
                    best = way.sqrMagnitude;
                    found = t;
                }
            }
            if (found != null) About(found);
            else if (!Showing) Think(null, Thoughts.Nothing[_nothing++ % Thoughts.Nothing.Length]);
        }

        private void About(Thing t)
        {
            if (t.ground)
            {
                _underfoot++;
                if (_underfoot == 16) Think(t, Thoughts.Floor[0]);
                else if (_underfoot == 48) Think(t, Thoughts.Floor[1]);
                return;
            }
            if (t.lines.Length == 0) return;
            if (Showing && _on == t) return;          // he is still on that one

            _seen.TryGetValue(t, out int n);
            if (n < t.lines.Length)
            {
                if (Think(t, t.lines[n])) _seen[t] = n + 1;
            }
            // After that he mentions it the first time, and then only now and
            // then: somebody may just be trying to walk to the desk.
            else if ((n - t.lines.Length) % 3 != 0 || Think(t, Thoughts.Again[_again++ % Thoughts.Again.Length]))
                _seen[t] = n + 1;
        }

        /// <summary>
        /// Where the ray meets the thing itself, and not the box round it. A
        /// box round a palm tree is mostly window. A window, on the other hand,
        /// is mostly hole, and the hole is the window: those are taken whole.
        /// </summary>
        private static bool Hit(MeshRenderer part, Ray ray, float within, out float d)
        {
            d = float.MaxValue;
            if (part == null || !part.enabled || !part.bounds.IntersectRay(ray, out float box) || box > within) return false;
            if (part.name.Contains("Window")) { d = box; return true; }
            var filter = part.GetComponent<MeshFilter>();
            Mesh m = filter != null ? filter.sharedMesh : null;
            if (m == null || !m.isReadable) { d = box; return true; }

            Matrix4x4 into = part.transform.worldToLocalMatrix;
            Vector3 o = into.MultiplyPoint3x4(ray.origin), w = into.MultiplyVector(ray.direction);
            m.GetVertices(Points);
            for (int s = 0; s < m.subMeshCount; s++)
            {
                m.GetTriangles(Corners, s);
                for (int i = 0; i + 2 < Corners.Count; i += 3)
                {
                    Vector3 a = Points[Corners[i]], ab = Points[Corners[i + 1]] - a, ac = Points[Corners[i + 2]] - a;
                    Vector3 p = Vector3.Cross(w, ac);
                    float det = Vector3.Dot(ab, p);
                    if (det > -1e-8f && det < 1e-8f) continue;
                    Vector3 t = o - a;
                    float u = Vector3.Dot(t, p) / det;
                    if (u < 0f || u > 1f) continue;
                    Vector3 q = Vector3.Cross(t, ab);
                    float v = Vector3.Dot(w, q) / det;
                    if (v < 0f || u + v > 1f) continue;
                    float at = Vector3.Dot(ac, q) / det;
                    if (at > 0f && at < d) d = at;
                }
            }
            return d < within;
        }

        private static readonly List<Vector3> Points = new List<Vector3>();
        private static readonly List<int> Corners = new List<int>();

        // ------------------------------------------------------------ thinking it

        private bool Quiet => (runner != null && runner.Busy) || (hideWhileOpen != null && hideWhileOpen.activeSelf) || !player.enabled;

        /// <summary>False if it was not the moment. Then it never happened, and he can think it later.</summary>
        private bool Think(Thing about, string thought)
        {
            bool somebodyElse = AudioMix.Speaking && Time.unscaledTime > _mine;
            if (Quiet || somebodyElse) return false;

            _on = about;
            float voiced = VoicePlayer.Speak(thought);
            if (voiced <= 0f && Time.unscaledTime < _mine) VoicePlayer.Silence();
            _mine = Time.unscaledTime + voiced;
            _until = Time.time + Mathf.Max(voiced + 1.1f, 1.6f + thought.Length * 0.052f);
            _shownAt = Time.time;

            words.text = thought;
            Fit();
            Debug.Log($"Thought: {(about != null ? about.name : "-")}: {thought}");
            return true;
        }

        private void Hush(NpcController _) => Hush();

        private void Hush()
        {
            if (Time.unscaledTime < _mine) { VoicePlayer.Silence(); _mine = 0f; }
            _until = 0f;
        }

        /// <summary>As narrow as it can be without going past three lines or so, and a whole number of bumps.</summary>
        private void Fit()
        {
            float across = ((RectTransform)bubble.transform).rect.width - 2f * Margin;
            float widest = Mathf.Min(Widest, across - 2f * Edge);
            float one = words.preferredWidth;
            float want = one <= 260f ? one : Mathf.Clamp(one / Mathf.Ceil(one / widest) + 40f, 260f, widest);

            float w = Mathf.Ceil((want + 2f * Edge) / Bump) * Bump;
            if (w > across) w = Mathf.Floor(across / Bump) * Bump;
            words.rectTransform.sizeDelta = new Vector2(w - 2f * Edge, 0f);
            float h = Mathf.Ceil((words.preferredHeight + 2f * Edge - 8f) / Bump) * Bump;
            cloud.sizeDelta = new Vector2(w, Mathf.Max(3f * Bump, h));
        }

        private void LateUpdate()
        {
            if (Showing && Quiet) Hush();

            float want = Showing ? 1f : 0f;
            bubble.alpha = Mathf.MoveTowards(bubble.alpha, want, Time.unscaledDeltaTime * (want > 0f ? 9f : 4f));
            if (bubble.alpha <= 0f) return;

            Camera cam = Camera.main;
            if (cam == null || player.spriteRenderer == null) return;

            Bounds him = player.spriteRenderer.bounds;
            Vector3 head = cam.WorldToScreenPoint(new Vector3(him.center.x, him.max.y, him.center.z));
            var all = (RectTransform)bubble.transform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(all, head, null, out Vector2 at);

            Rect r = all.rect;
            Vector2 size = cloud.sizeDelta;
            float pop = Mathf.Clamp01((Time.time - _shownAt) / 0.16f);
            pop = 1f - (1f - pop) * (1f - pop);

            // Up and to his right, unless that is off the side.
            float x = Mathf.Clamp(at.x + 44f, r.xMin + Margin + size.x / 2f, r.xMax - Margin - size.x / 2f);
            float y = Mathf.Clamp(at.y + 50f + size.y / 2f, r.yMin + Margin + size.y / 2f, r.yMax - UnderPrompt - size.y / 2f);
            cloud.anchoredPosition = new Vector2(x, y);
            cloud.localScale = Vector3.one * Mathf.Lerp(0.7f, 1f, pop);
            near.anchoredPosition = at + new Vector2(8f, 12f);
            far.anchoredPosition = at + new Vector2(20f, 32f);
        }
    }
}
